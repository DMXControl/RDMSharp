using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A setting the device selects from a numbered list, with a text for every entry:
/// CURVE (E1.37-1 4.6), OUTPUT_RESPONSE_TIME (4.8) and MODULATION_FREQUENCY (4.10).
/// <list type="bullet">
/// <item>GET returns the current entry and the number of entries, the entries are numbered from 1 without gaps.</item>
/// <item>SET selects an entry, an entry the device does not have is NACKed with DATA_OUT_OF_RANGE.</item>
/// <item>The text of an entry is read with the description parameter, by its number.</item>
/// </list>
/// On a remote device a value read from the device only updates the module; only a call of the user sends a SET,
/// and the module shows the new entry once the device accepted it.
/// </summary>
/// <typeparam name="TResponse">The GET response of the setting (current entry and number of entries).</typeparam>
/// <typeparam name="TDescription">The GET response of the description of one entry.</typeparam>
public abstract class AbstractSelectionParameterIDModule<TResponse, TDescription> : AbstractParameterIDModule, ISelectionModule
    where TResponse : class
    where TDescription : class
{
    // initialized before the base constructor subscribes to the device, so an early event finds them
    private readonly object stateLock = new object();
    private readonly ConcurrentDictionary<byte, string> idDescriptionPair = new ConcurrentDictionary<byte, string>();

    private readonly IReadOnlyList<TDescription> generatedDescriptions;
    private readonly byte initialId;

    /// <summary>The parameter of the setting, e.g. CURVE.</summary>
    protected abstract ERDM_Parameter SelectionParameter { get; }
    /// <summary>The parameter of the descriptions, e.g. CURVE_DESCRIPTION.</summary>
    protected abstract ERDM_Parameter DescriptionParameter { get; }
    /// <summary>The name used in texts and messages, e.g. "Curve".</summary>
    protected abstract string EntryName { get; }

    protected abstract byte IdOf(TDescription description);
    protected abstract string TextOf(TDescription description);
    protected abstract byte CurrentIdOf(TResponse response);
    protected abstract byte CountOf(TResponse response);
    protected abstract TResponse CreateResponse(byte currentId, byte count);

    /// <summary>A generated device: <paramref name="descriptions"/> are its entries, numbered from 1 without gaps.</summary>
    protected AbstractSelectionParameterIDModule(string name, ERDM_Parameter[] parameters, byte initialId, IEnumerable<TDescription> descriptions) : base(
        name,
        parameters)
    {
        var list = (descriptions ?? Array.Empty<TDescription>()).Where(d => d is not null).ToList();

        var used = new HashSet<byte>();
        foreach (var description in list)
            if (!used.Add(IdOf(description)))
                throw new ArgumentException($"{IdOf(description)} already used as {EntryName} ID", nameof(descriptions));

        // E1.37-1 4.6/4.8/4.10: the entries are numbered from 1 to the number of entries
        if (used.Count != 0 && (used.Min() != 1 || used.Max() != used.Count))
            throw new ArgumentException($"The {EntryName} IDs have to be numbered from 1 to {used.Count} without gaps, given: {string.Join(", ", used.OrderBy(id => id))}", nameof(descriptions));

        if (!used.Contains(initialId))
            throw new ArgumentOutOfRangeException(nameof(initialId), $"No {EntryName} found with ID: {initialId}");

        generatedDescriptions = list.OrderBy(IdOf).ToList().AsReadOnly();
        this.initialId = initialId;
        count = (byte)generatedDescriptions.Count;
        foreach (var description in generatedDescriptions)
            idDescriptionPair[IdOf(description)] = TextOf(description);
    }

    /// <summary>A remote device: the module shows what the device reports.</summary>
    protected AbstractSelectionParameterIDModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter[] parameters) : base(
        remoteDevice,
        name,
        parameters)
    {
        if (ParentRemoteDevice.TryGetParameterValue(DescriptionParameter, out object descriptions))
            applyDescriptions(descriptions);
        if (ParentRemoteDevice.TryGetParameterValue(SelectionParameter, out object value) && value is TResponse response)
            fillFromRemote(response);
    }

    /// <summary>The entries of a generated device, ordered by their ID.</summary>
    protected IReadOnlyList<TDescription> GeneratedDescriptions => generatedDescriptions;

    private byte? currentId;
    /// <summary>
    /// The current entry, <c>null</c> until known. Setting it on a remote device sends a SET; the value changes once the device accepted it.
    /// </summary>
    public byte? CurrentId
    {
        get => currentId;
        set
        {
            if (value is not byte id)
                return;

            if (ParentRemoteDevice is not null)
            {
                if (currentId == id)
                    return;
                RunSafe(async () =>
                {
                    // a rejected SET leaves the value as it is: the change notification lets a view show it again
                    if (!await SelectAsync(id))
                        OnPropertyChanged(nameof(CurrentId));
                });
                return;
            }
            if (ParentGeneratedDevice is not null)
            {
                applyGenerated(id);
                return;
            }
            updateCurrentId(id);
        }
    }

    private byte? count;
    /// <summary>The number of entries, <c>null</c> until known.</summary>
    public byte? Count
    {
        get => count;
        private set
        {
            bool changed;
            lock (stateLock)
            {
                changed = count != value;
                count = value;
            }
            if (changed)
                OnPropertyChanged();
        }
    }

    /// <summary>The text of every entry by its ID; an entry without a description (yet) has a placeholder text.</summary>
    public IReadOnlyDictionary<byte, string> IdDescriptionPair => idDescriptionPair;

    private void updateCurrentId(byte id)
    {
        bool changed;
        lock (stateLock)
        {
            changed = currentId != id;
            currentId = id;
        }
        if (changed)
            OnPropertyChanged(nameof(CurrentId));
    }

    private void applyGenerated(byte id)
    {
        if (!generatedDescriptions.Any(d => IdOf(d) == id))
            throw new ArgumentOutOfRangeException(nameof(id), $"No {EntryName} found with ID: {id}");
        updateCurrentId(id);
        ParentGeneratedDevice.setParameterValue(SelectionParameter, CreateResponse(id, count ?? 0));
    }

    /// <summary>Selects the entry <paramref name="id"/>; on a remote device <c>true</c> when the device accepted it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The device has no entry <paramref name="id"/>.</exception>
    protected async Task<bool> SelectAsync(byte id)
    {
        if (ParentGeneratedDevice is not null)
        {
            applyGenerated(id);
            return true;
        }
        if (ParentRemoteDevice is not null)
        {
            if (!idDescriptionPair.ContainsKey(id))
                throw new ArgumentOutOfRangeException(nameof(id), $"No {EntryName} found with ID: {id}");
            if (!await ParentRemoteDevice.SetParameter(SelectionParameter, id))
                return false;
            updateCurrentId(id);
            return true;
        }
        updateCurrentId(id);
        return true;
    }

    Task<bool> ISelectionModule.SetValueAsync(byte id) => SelectAsync(id);

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        if (generatedDescriptions.Count != 0)
        {
            var descriptions = new ConcurrentDictionary<object, object>();
            foreach (var description in generatedDescriptions)
                descriptions.TryAdd(IdOf(description), description);
            device.setParameterValue(DescriptionParameter, descriptions);
        }
        applyGenerated(initialId);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (ParentRemoteDevice is null)
            return;

        if (parameter == DescriptionParameter)
            applyDescriptions(newValue);
        else if (parameter == SelectionParameter && newValue is TResponse response)
            fillFromRemote(response);
    }

    /// <summary>A description, or the dictionary of all descriptions read so far, replaces the placeholder texts.</summary>
    private void applyDescriptions(object value)
    {
        bool changed = false;
        if (value is TDescription description)
            changed = setDescription(description);
        else if (value is ConcurrentDictionary<object, object> dict)
            foreach (var entry in dict.Values.OfType<TDescription>())
                changed |= setDescription(entry);
        if (changed)
            OnPropertyChanged(nameof(IdDescriptionPair));
    }
    private bool setDescription(TDescription description)
    {
        byte id = IdOf(description);
        string text = TextOf(description);
        if (idDescriptionPair.TryGetValue(id, out string old) && old == text)
            return false;
        idDescriptionPair[id] = text;
        return true;
    }

    /// <summary>The value the device reports: the module shows it, nothing is sent back to the device.</summary>
    private void fillFromRemote(TResponse response)
    {
        byte newCount = CountOf(response);
        Count = newCount;

        bool changed = false;
        // every entry can be selected, also before (or without) its description
        for (int id = 1; id <= newCount; id++)
            changed |= idDescriptionPair.TryAdd((byte)id, $"{EntryName} {id}");
        foreach (var id in idDescriptionPair.Keys.Where(id => id > newCount || id == 0).ToList())
            changed |= idDescriptionPair.TryRemove(id, out _);
        if (changed)
            OnPropertyChanged(nameof(IdDescriptionPair));

        updateCurrentId(CurrentIdOf(response));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (parameter == SelectionParameter)
            return command == ERDM_Command.SET_COMMAND;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == SelectionParameter && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.Value is not byte id)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (!generatedDescriptions.Any(d => IdOf(d) == id))
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            try
            {
                applyGenerated(id);
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex);
                return response(message, ERDM_NackReason.HARDWARE_FAULT);
            }
            return response(message);
        }
        return base.handleRequest(message);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.DestUID = request.SourceUID;
        message.SourceUID = request.DestUID;
        message.Parameter = request.Parameter;
        message.Command = ERDM_Command.SET_COMMAND_RESPONSE;
        return message;
    }
}
