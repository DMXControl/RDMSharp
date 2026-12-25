using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// NACK_DESCRIPTION (E1.20-2025): the text of a NACK reason. Above all a manufacturer specific reason (0x8000 and above) has no
/// meaning without it. A remote device asks for the text of each such reason once, when the first NACK with it comes.
/// </summary>
public sealed class NackDescriptionModule : AbstractParameterIDModule
{
    private const string _moduleName = "NackDescription";
    private const string _moduleDisplayName = "NACK Descriptions";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.NACK_DESCRIPTION };

    public override string DisplayName => _moduleDisplayName;

    private readonly ConcurrentDictionary<ushort, string> descriptions = new ConcurrentDictionary<ushort, string>();
    private readonly ConcurrentDictionary<ushort, Task<string>> requests = new ConcurrentDictionary<ushort, Task<string>>();

    // the texts of all remote devices: a NACK in the list of messages only knows the UID of the device
    private static readonly ConcurrentDictionary<(UID Device, ushort Reason), string> byDevice = new ConcurrentDictionary<(UID, ushort), string>();

    /// <summary>The text a remote device gave for <paramref name="reason"/> (NACK_DESCRIPTION), <c>null</c> if none is known.</summary>
    public static string Lookup(UID device, ERDM_NackReason reason)
        => byDevice.TryGetValue((device, (ushort)reason), out string text) ? text : null;

    /// <summary>The texts known so far by NACK reason.</summary>
    public IReadOnlyDictionary<ushort, string> Descriptions => descriptions;

    /// <summary>A generated device that describes <paramref name="descriptions"/> (manufacturer specific reasons, or its own text of a standard one).</summary>
    public NackDescriptionModule(params RDMNackDescription[] descriptions) : base(
        _moduleName,
        _moduleParameters)
    {
        foreach (var d in descriptions ?? Array.Empty<RDMNackDescription>())
            this.descriptions[d.NackReason] = d.Description;
    }
    public NackDescriptionModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
        // the device may have answered with such reasons before the module was made
        foreach (var reason in remoteDevice.ManufacturerNackReasons)
            Learn(reason);
    }

    /// <summary>A reason without a name in the standard: its meaning is up to the manufacturer.</summary>
    public static bool IsManufacturerSpecific(ERDM_NackReason reason) => !Enum.IsDefined(typeof(ERDM_NackReason), reason);

    /// <summary>The text of <paramref name="reason"/>, from the device if it gave one, else the name of the standard; <c>null</c> for an unknown manufacturer reason.</summary>
    public string Describe(ERDM_NackReason reason)
    {
        if (descriptions.TryGetValue((ushort)reason, out string text) && !string.IsNullOrWhiteSpace(text))
            return text;
        return IsManufacturerSpecific(reason) ? null : reason.ToString();
    }

    /// <summary>
    /// The text of <paramref name="reason"/> as the device gives it (NACK_DESCRIPTION), asked for once; <c>null</c> if the device has none.
    /// </summary>
    public Task<string> GetDescription(ushort reason)
    {
        if (descriptions.TryGetValue(reason, out string known))
            return Task.FromResult(known);
        if (ParentRemoteDevice is null)
            return Task.FromResult<string>(null);
        return requests.GetOrAdd(reason, request);
    }

    private async Task<string> request(ushort reason)
    {
        // not from the thread that handles the answer with the NACK: the request waits for an answer itself
        await Task.Yield();
        object answer = null;
        try
        {
            answer = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.NACK_DESCRIPTION, reason);
        }
        catch (Exception)
        {
            // no answer: asked again with the next NACK
        }
        if (answer is not RDMNackDescription description || description.NackReason != reason)
        {
            requests.TryRemove(reason, out _);
            return null;
        }
        descriptions[reason] = description.Description;
        byDevice[(ParentRemoteDevice.UID, reason)] = description.Description;
        OnPropertyChanged(nameof(Descriptions));
        return description.Description;
    }

    /// <summary>Called for every NACK of the remote device: a manufacturer specific reason is described.</summary>
    internal void Learn(ERDM_NackReason reason)
    {
        if (IsManufacturerSpecific(reason) && reason != (ERDM_NackReason)0xFFFF)
            _ = Task.Run(() => GetDescription((ushort)reason));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.NACK_DESCRIPTION && command == ERDM_Command.GET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.NACK_DESCRIPTION && message.Command == ERDM_Command.GET_COMMAND)
        {
            if (message.PDL != 2 || message.Value is not ushort reason)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            // E1.20-2025 10.4.6: only the manufacturer specific reasons (0x8000-0xFFFF) are described, any other is out of range
            if (reason < 0x8000)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            string text = Describe((ERDM_NackReason)reason);
            if (text is null)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            var answer = response(message);
            answer.ParameterData = new RDMNackDescription(reason, text).ToPayloadData();
            return answer;
        }
        return base.handleRequest(message);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.SourceUID = request.DestUID;
        message.DestUID = request.SourceUID;
        message.SubDevice = request.SubDevice;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        message.Parameter = request.Parameter;
        return message;
    }
}
