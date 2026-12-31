using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A parameter of a manufacturer that is one of a few numbered choices (one byte), without a parameter that gives the texts: they come
/// from the labels of the define (first field of the GET response). With such a parameter see <see cref="AbstractIdDescriptionModule"/>.
/// The device answers the value alone or, as an <see cref="IRDMPayloadObjectOneOf"/>, the value and the number of values.
/// A choice of the user is sent to the device; <see cref="CurrentId"/> changes when the device accepted it.
/// </summary>
public abstract class AbstractChoiceModule : AbstractParameterIDModule
{
    private readonly ERDM_Parameter parameter;

    protected AbstractChoiceModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter parameter) : base(remoteDevice, name, parameter)
    {
        this.parameter = parameter;
        IdDescriptionPair = labelsOf(remoteDevice, parameter);
        if (remoteDevice.TryGetParameterValue(parameter, out object value))
            fromDevice(value);
    }

    private static IReadOnlyDictionary<byte, string> labelsOf(AbstractRemoteRDMDevice device, ERDM_Parameter parameter)
    {
        var info = device.DeviceInfo;
        MetadataJSONObjectDefine define = null;
        try
        {
            define = MetadataFactory.GetDefine(new ParameterBag(parameter, device.UID.ManufacturerID, info?.DeviceModelId, info?.SoftwareVersionId));
        }
        catch (DefineNotFoundException)
        {
            // no texts: the value is shown as its number
        }
        Command? command = null;
        define?.GetCommand(Command.ECommandDublicate.GetResponse, out command);
        var field = command?.SingleField ?? command?.ListOfFields?.FirstOrDefault();
        var labels = field?.IntegerType_UInt8?.Labels ?? [];
        return labels.ToDictionary(l => Convert.ToByte(l.Value), l => l.DisplayName ?? l.Name);
    }

    /// <summary>The text of every choice by its number.</summary>
    public IReadOnlyDictionary<byte, string> IdDescriptionPair { get; }

    private byte? currentId;
    /// <summary>The choice of the device (null until known); set by the user it is sent to the device.</summary>
    public byte? CurrentId
    {
        get => currentId;
        set
        {
            if (value is not byte id || id == currentId)
                return;
            RunSafe(async () =>
            {
                // a refused SET leaves the value as it is: the notification lets a view show it again
                if (!await SetValueAsync(id))
                    OnPropertyChanged(nameof(CurrentId));
            });
        }
    }

    private byte? count;
    /// <summary>The number of values as the device tells it, null if it does not. Not every device counts right: it limits no choice.</summary>
    public byte? Count => count;

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == this.parameter)
            fromDevice(newValue);
    }

    /// <summary>The value of the device: shown, not sent back.</summary>
    private void fromDevice(object value)
    {
        if (value is byte id)
            show(id);
        else if (value is IRDMPayloadObjectOneOf { Index: byte current } choice)
        {
            if (choice.Count is byte values && count != values)
            {
                count = values;
                OnPropertyChanged(nameof(Count));
            }
            show(current);
        }
    }

    private void show(byte id)
    {
        if (currentId == id)
            return;
        currentId = id;
        OnPropertyChanged(nameof(CurrentId));
    }

    /// <summary>Sends the choice to the device; <c>true</c> when the device accepted it.</summary>
    public async Task<bool> SetValueAsync(byte id)
    {
        if (!await ParentRemoteDevice.SetParameter(parameter, id))
            return false;
        show(id);
        return true;
    }
}
