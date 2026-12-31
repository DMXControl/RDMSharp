using RDMSharp.PayloadObject;
using RDMSharp.Metadata;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A status message of a remote device as seen over time: the last message with the same sub-device and status ID, when it came first
/// and last and whether the device cleared it.
/// </summary>
public sealed class StatusMessageEntry
{
    public ushort SubDeviceId { get; }
    public ushort StatusMessageId { get; }
    /// <summary>ADVISORY, WARNING or ERROR (without the cleared flag).</summary>
    public ERDM_Status Type { get; }
    public bool Cleared { get; }
    public short DataValue1 { get; }
    public short DataValue2 { get; }
    /// <summary>The text: from the standard, from STATUS_ID_DESCRIPTION for a manufacturer specific ID, else the ID.</summary>
    public string Text { get; }
    public DateTime FirstSeen { get; }
    public DateTime LastSeen { get; }

    public StatusMessageEntry(RDMStatusMessage message, string text, DateTime firstSeen, DateTime lastSeen)
    {
        SubDeviceId = message.SubDeviceId;
        StatusMessageId = message.StatusMessage;
        Cleared = message.EStatusType.HasFlag(ERDM_Status.CLEARED) && message.EStatusType != ERDM_Status.CLEARED;
        Type = Cleared ? (ERDM_Status)((byte)message.EStatusType & 0x0F) : message.EStatusType;
        DataValue1 = message.DataValue1;
        DataValue2 = message.DataValue2;
        Text = text;
        FirstSeen = firstSeen;
        LastSeen = lastSeen;
    }

    public override string ToString() => $"{LastSeen:HH:mm:ss} {SubDeviceId} {Type}{(Cleared ? " (cleared)" : "")}: {Text}";
}

public sealed class StatusMessagesModule : AbstractParameterIDModule
{
    private const string _moduleName = "StatusMessages";
    private const string _moduleDisplayName = "Status Messages";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.STATUS_MESSAGES,
        ERDM_Parameter.CLEAR_STATUS_ID
    };

    public override string DisplayName => _moduleDisplayName;

    private readonly ConcurrentDictionary<int, RDMStatusMessage> statusMessages = new ConcurrentDictionary<int, RDMStatusMessage>();
    private int lastStatusMessageId = -1;
    public IReadOnlyDictionary<int, RDMStatusMessage> StatusMessages { get { return statusMessages.AsReadOnly(); } }
    public StatusMessagesModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    /// <summary>
    /// A generated device that also describes status IDs (STATUS_ID_DESCRIPTION, E1.20 10.3.3), above all its manufacturer specific
    /// ones (0x8000-0xFFDF). A text is up to 32 bytes.
    /// </summary>
    public StatusMessagesModule(IReadOnlyDictionary<ushort, string> statusIdDescriptions) : base(
        _moduleName,
        statusIdDescriptions is { Count: > 0 } ? _moduleParameters.Append(ERDM_Parameter.STATUS_ID_DESCRIPTION).ToArray() : _moduleParameters)
    {
        if (statusIdDescriptions is not null)
            foreach (var pair in statusIdDescriptions)
                if (pair.Value is not null)
                    this.statusIdDescriptions[pair.Key] = pair.Value;
    }
    public StatusMessagesModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.STATUS_MESSAGES, new RDMStatusMessage[0]);
    }

    /// <summary>The most entries kept of a remote device, the oldest go first.</summary>
    public const int MAX_ENTRIES = 200;

    private readonly ConcurrentDictionary<(ushort SubDevice, ushort Id), StatusMessageEntry> entries = new();
    private readonly object entriesLock = new object();
    private readonly ConcurrentDictionary<ushort, string> statusIdDescriptions = new();

    /// <summary>
    /// The status messages a remote device reported, newest first. A GET of STATUS_MESSAGES only returns what is new since the last one,
    /// so they are collected here: a message replaces the one with the same sub-device and status ID, a cleared one marks it cleared.
    /// </summary>
    public IReadOnlyList<StatusMessageEntry> Entries => entries.Values.OrderByDescending(e => e.LastSeen).ToList();

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (ParentRemoteDevice is null || parameter != ERDM_Parameter.STATUS_MESSAGES || newValue is not RDMStatusMessage[] messages || messages.Length == 0)
            return;
        var now = DateTime.Now;
        foreach (var message in messages)
            add(message, now);
        OnPropertyChanged(nameof(Entries));
    }

    private void add(RDMStatusMessage message, DateTime now)
    {
        var key = (message.SubDeviceId, message.StatusMessage);
        var text = describe(message);
        // the regular polling and RequestMessages can bring messages at the same time
        lock (entriesLock)
        {
            entries.AddOrUpdate(key,
                _ => new StatusMessageEntry(message, text, now, now),
                (_, old) => new StatusMessageEntry(message, text, old.FirstSeen, now));
            while (entries.Count > MAX_ENTRIES)
            {
                var oldest = entries.OrderBy(e => e.Value.LastSeen).First().Key;
                entries.TryRemove(oldest, out _);
            }
        }
        if (isManufacturerSpecific(message.StatusMessage) && !statusIdDescriptions.ContainsKey(message.StatusMessage))
            _ = Task.Run(() => requestStatusIdDescription(message.StatusMessage));
    }

    private static bool isManufacturerSpecific(ushort id) => id >= 0x8000 && id <= 0xFFDF;

    private string describe(RDMStatusMessage message)
    {
        if (statusIdDescriptions.TryGetValue(message.StatusMessage, out string text) && !string.IsNullOrWhiteSpace(text))
            return text;
        text = message.FormatedString;
        return string.IsNullOrWhiteSpace(text) ? $"Status 0x{message.StatusMessage:X4} ({message.DataValue1}, {message.DataValue2})" : text;
    }

    /// <summary>The text of a manufacturer specific status ID (STATUS_ID_DESCRIPTION), asked for once.</summary>
    private async Task requestStatusIdDescription(ushort id)
    {
        if (!statusIdDescriptions.TryAdd(id, null))
            return;
        if (ParentRemoteDevice?.DeviceModel?.GetSupportedParameters()?.Any(p => p.Parameter == ERDM_Parameter.STATUS_ID_DESCRIPTION && p.IsSupported) != true)
            return;
        try
        {
            if (await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.STATUS_ID_DESCRIPTION, id) is not string text)
                return;
            statusIdDescriptions[id] = text;
            lock (entriesLock)
                foreach (var entry in entries.Where(e => e.Key.Id == id).ToList())
                    entries[entry.Key] = new StatusMessageEntry(
                    new RDMStatusMessage(entry.Value.SubDeviceId, entry.Value.Cleared ? entry.Value.Type | ERDM_Status.CLEARED : entry.Value.Type, (ERDM_StatusMessage)id, entry.Value.DataValue1, entry.Value.DataValue2),
                    text, entry.Value.FirstSeen, entry.Value.LastSeen);
            OnPropertyChanged(nameof(Entries));
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex);
        }
    }

    /// <summary>Forgets the collected messages of the remote device (the device keeps its own).</summary>
    public void ClearEntries()
    {
        lock (entriesLock)
            entries.Clear();
        OnPropertyChanged(nameof(Entries));
    }

    /// <summary>Asks the remote device for its status messages, all of them from ADVISORY up (STATUS_MESSAGES).</summary>
    public async Task<bool> RequestMessages()
    {
        if (ParentRemoteDevice is null)
            return false;
        var answer = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.STATUS_MESSAGES, ERDM_Status.ADVISORY);
        if (answer is not RDMStatusMessage[] messages)
            return false;
        var now = DateTime.Now;
        foreach (var message in messages)
            add(message, now);
        OnPropertyChanged(nameof(Entries));
        return true;
    }

    /// <summary>Clears the status messages in the remote device (CLEAR_STATUS_ID) and the collected ones.</summary>
    public async Task<bool> ClearStatusIds()
    {
        if (ParentRemoteDevice is null)
            return false;
        bool ok = await ParentRemoteDevice.SetParameter(ERDM_Parameter.CLEAR_STATUS_ID);
        if (ok)
            ClearEntries();
        return ok;
    }
    /// <summary>
    /// The queue was flushed by CLEAR_STATUS_ID (generated device). E1.20 10.3.4: the device shall report every status condition that
    /// still persists again afterwards; the application does this here with <see cref="AddStatusMessage"/>.
    /// </summary>
    public event EventHandler StatusMessagesCleared;

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is null)
            return base.IsHandlingParameter(parameter, command);

        // CLEAR_STATUS_ID is SET only; a GET is answered by the device with UNSUPPORTED_COMMAND_CLASS from the define
        if (parameter == ERDM_Parameter.CLEAR_STATUS_ID)
            return command == ERDM_Command.SET_COMMAND;

        if (parameter == ERDM_Parameter.STATUS_ID_DESCRIPTION)
            return command == ERDM_Command.GET_COMMAND && SupportedParameters.Contains(ERDM_Parameter.STATUS_ID_DESCRIPTION);

        return base.IsHandlingParameter(parameter, command);
    }

    /// <summary>GET STATUS_ID_DESCRIPTION (E1.20 10.3.3) from the texts the module was built with; an ID without text is out of range.</summary>
    private RDMMessage handleStatusIdDescription(RDMMessage message)
    {
        RDMMessage answer;
        if (message.Value is not ushort id)
            answer = new RDMMessage(ERDM_NackReason.FORMAT_ERROR);
        else if (!statusIdDescriptions.TryGetValue(id, out string text) || text is null)
            answer = new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE);
        else
        {
            var bag = new ParameterBag(ERDM_Parameter.STATUS_ID_DESCRIPTION, ParentGeneratedDevice.UID.ManufacturerID);
            var branch = DataTreeBranch.FromObject(text, null, bag, ERDM_Command.GET_COMMAND_RESPONSE);
            answer = new RDMMessage
            {
                ParameterData = MetadataFactory.GetResponseMessageData(bag, branch).FirstOrDefault() ?? Array.Empty<byte>()
            };
        }
        answer.SourceUID = message.DestUID;
        answer.DestUID = message.SourceUID;
        answer.SubDevice = message.SubDevice;
        answer.Command = ERDM_Command.GET_COMMAND_RESPONSE;
        answer.Parameter = message.Parameter;
        return answer;
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.STATUS_ID_DESCRIPTION && message.Command == ERDM_Command.GET_COMMAND)
            return handleStatusIdDescription(message);

        if (message.Parameter == ERDM_Parameter.CLEAR_STATUS_ID)
            if (message.Command == ERDM_Command.SET_COMMAND)
            {
                if (message.PDL == 0)
                {
                    try
                    {
                        // E1.20 10.3.4: the queue is flushed, the device answers STATUS_MESSAGES with the empty queue from now on
                        statusMessages?.Clear();
                        Publish();
                        OnPropertyChanged(nameof(StatusMessages));
                        StatusMessagesCleared?.InvokeFailSafe(this, EventArgs.Empty);
                    }
                    catch (Exception ex)
                    {
                        Logger?.LogError(ex);
                        return new RDMMessage(ERDM_NackReason.HARDWARE_FAULT)
                        {
                            DestUID = message.SourceUID,
                            SourceUID = message.DestUID,
                            Parameter = message.Parameter,
                            Command = ERDM_Command.SET_COMMAND_RESPONSE
                        };
                    }
                    return new RDMMessage()
                    {
                        DestUID = message.SourceUID,
                        SourceUID = message.DestUID,
                        Parameter = message.Parameter,
                        Command = ERDM_Command.SET_COMMAND_RESPONSE,
                    };
                }
                return new RDMMessage(ERDM_NackReason.FORMAT_ERROR)
                {
                    DestUID = message.SourceUID,
                    SourceUID = message.DestUID,
                    Parameter = message.Parameter,
                    Command = ERDM_Command.SET_COMMAND_RESPONSE
                };
            }
        return base.handleRequest(message);
    }
    /// <summary>
    /// Hands the messages to the generated device, which answers them: a sub device with a report threshold
    /// (<see cref="SubDeviceStatusReportThresholdModule"/>) only those from the threshold on.
    /// </summary>
    internal void Publish()
    {
        if (ParentGeneratedDevice is null)
            return;
        var threshold = ParentGeneratedDevice.Modules.OfType<SubDeviceStatusReportThresholdModule>().FirstOrDefault();
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.STATUS_MESSAGES,
            this.statusMessages.Select(sm => sm.Value).Where(m => threshold?.Reports(m.EStatusType) ?? true).ToArray());
    }
    public void AddStatusMessage(RDMStatusMessage statusMessage)
    {
        // a new ID for every message, also when messages are added from several threads at once; the IDs only grow, so the device
        // can tell which messages a controller already got
        int id = Interlocked.Increment(ref lastStatusMessageId);
        if (this.statusMessages.TryAdd(id, statusMessage))
        {
            Publish();
            OnPropertyChanged(nameof(StatusMessages));
        }
    }
    public void ClearStatusMessage(RDMStatusMessage statusMessage)
    {
        this.statusMessages.Where(s => s.Value.Equals(statusMessage)).ToList().ForEach(s =>
        {
            s.Value.Clear();
        });
        Publish();
        OnPropertyChanged(nameof(StatusMessages));
    }
    public void RemoveStatusMessage(RDMStatusMessage statusMessage)
    {
        bool succes = false;
        this.statusMessages.Where(s => s.Value.Equals(statusMessage)).ToList().ForEach(s =>
        {
            if (this.statusMessages.TryRemove(s.Key, out _))
                succes = true;
        });
        if (succes)
        {
            Publish();
            OnPropertyChanged(nameof(StatusMessages));
        }
    }
}