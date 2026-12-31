using RDMSharp.PayloadObject;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A parameter of a manufacturer that is one of a few numbered choices (one byte), with a second parameter that gives the text of
/// every choice by its number (e.g. a curve and its descriptions). The value of the device and the texts come by themselves, in any
/// order; a choice of the user (<see cref="CurrentId"/>) is sent to the device, a value of the device is not sent back.
/// Until the device gives its texts (some firmware does not have the second parameter) the labels of the define are used.
/// </summary>
public abstract class AbstractIdDescriptionModule : AbstractParameterIDModule, ISelectionModule
{
    private readonly ERDM_Parameter valueParameter;
    private readonly ERDM_Parameter descriptionParameter;
    private readonly object sync = new object();

    protected AbstractIdDescriptionModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter valueParameter, ERDM_Parameter descriptionParameter)
        : base(remoteDevice, name, valueParameter, descriptionParameter)
    {
        this.valueParameter = valueParameter;
        this.descriptionParameter = descriptionParameter;
        if (remoteDevice is null)
            return;
        var labels = new Dictionary<byte, string>(AbstractChoiceModule.LabelsOf(remoteDevice, valueParameter));
        lock (sync)
            if (!textsOfDevice)
                idDescriptionPair = labels;
    }

    private byte? currentId;
    /// <summary>The choice of the device; set by the user it is sent to the device (and back to the old one when that fails).</summary>
    public byte? CurrentId
    {
        get => currentId;
        set
        {
            if (value is null || currentId == value)
                return;

            var backup = currentId;
            currentId = value;
            if (ParentRemoteDevice is null)
                return;
            RunSafe(async () =>
            {
                bool done = false;
                try
                {
                    done = await SetValueAsync(value.Value);
                }
                finally
                {
                    if (!done)
                        currentId = backup;
                    OnPropertyChanged(nameof(CurrentId));
                }
            });
        }
    }

    private byte? count;
    /// <summary>The number of choices the device gave a text for (null until the first text came).</summary>
    public byte? Count
    {
        get => count;
        private set
        {
            if (value == count)
                return;
            count = value;
            OnPropertyChanged();
        }
    }

    private Dictionary<byte, string> idDescriptionPair = new Dictionary<byte, string>();
    private bool textsOfDevice;
    /// <summary>The text of every choice by its number (a copy: it is replaced when a text comes). The first text of the device replaces all labels of the define.</summary>
    public IReadOnlyDictionary<byte, string> IdDescriptionPair => idDescriptionPair;

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (ParentRemoteDevice is null)
            return;

        if (parameter == valueParameter && newValue is byte id)
            fromDevice(id);
        else if (parameter == descriptionParameter && newValue is IRDMPayloadObjectOneOfDescription description)
            addDescription(description);
    }

    /// <summary>The value of the device: shown, not sent back.</summary>
    private void fromDevice(byte id)
    {
        if (currentId == id)
            return;
        currentId = id;
        OnPropertyChanged(nameof(CurrentId));
    }

    private void addDescription(IRDMPayloadObjectOneOfDescription description)
    {
        byte id;
        try
        {
            id = Convert.ToByte(description.Index);
        }
        catch (Exception ex) when (ex is InvalidCastException or OverflowException or FormatException)
        {
            return;
        }
        string text = description.Description ?? string.Empty;
        lock (sync)
        {
            if (textsOfDevice && idDescriptionPair.TryGetValue(id, out string known) && known == text)
                return;
            // a new dictionary: a reader that goes through the old one is not disturbed
            idDescriptionPair = textsOfDevice
                ? new Dictionary<byte, string>(idDescriptionPair) { [id] = text }
                : new Dictionary<byte, string> { [id] = text };
            textsOfDevice = true;
        }
        Count = (byte)idDescriptionPair.Count;
        OnPropertyChanged(nameof(IdDescriptionPair));
    }

    /// <summary>Sends the choice to the device. A number the texts of the device do not know is refused (without texts of the device every number is sent).</summary>
    public async Task<bool> SetValueAsync(byte id)
    {
        if (ParentRemoteDevice is null)
            return true;
        var known = IdDescriptionPair;
        if (textsOfDevice && !known.ContainsKey(id))
            throw new ArgumentOutOfRangeException(nameof(id), $"No {DisplayName} found with ID: {id}");
        return await ParentRemoteDevice.SetParameter(valueParameter, id);
    }
}
