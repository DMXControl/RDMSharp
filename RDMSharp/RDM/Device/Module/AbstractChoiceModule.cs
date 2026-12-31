using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A parameter of a manufacturer that is one of a few numbered choices (up to 255, also in a larger field), without a parameter that gives the texts: they come
/// from the labels of the define (first field of the GET response). With such a parameter see <see cref="AbstractIdDescriptionModule"/>.
/// The device answers the value alone or, as an <see cref="IRDMPayloadObjectOneOf"/>, the value and the number of values.
/// A choice of the user is sent to the device; <see cref="CurrentId"/> changes when the device accepted it.
/// </summary>
public abstract class AbstractChoiceModule : AbstractParameterIDModule, ISelectionModule
{
    private readonly ERDM_Parameter parameter;
    /// <summary>The type of the field: the device gets the number with its size.</summary>
    private readonly Type fieldType;

    protected AbstractChoiceModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter parameter) : base(remoteDevice, name, parameter)
    {
        this.parameter = parameter;
        IdDescriptionPair = labelsOf(remoteDevice, parameter, out fieldType);
        if (remoteDevice.TryGetParameterValue(parameter, out object value))
            fromDevice(value);
    }

    /// <summary>The labels of the define: the texts of the choices by their number (none without a define).</summary>
    internal static IReadOnlyDictionary<byte, string> LabelsOf(AbstractRemoteRDMDevice device, ERDM_Parameter parameter)
        => labelsOf(device, parameter, out _);

    private static IReadOnlyDictionary<byte, string> labelsOf(AbstractRemoteRDMDevice device, ERDM_Parameter parameter, out Type fieldType)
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
        fieldType = field?.IntegerType_UInt16 is not null ? typeof(ushort) : typeof(byte);
        var labels = field?.IntegerType_UInt8?.Labels ?? field?.IntegerType_UInt16?.Labels ?? [];
        string unit = unitOf(field?.IntegerType_UInt8?.Units ?? field?.IntegerType_UInt16?.Units);
        return labels.Where(l => l.Value is >= byte.MinValue and <= byte.MaxValue).GroupBy(l => (byte)l.Value)
            .ToDictionary(g => g.Key, g => withUnit(g.First().DisplayName ?? g.First().Name));

        // the unit belongs to labels that are numbers ("1581.18" is "1581.18 Hz"), not to texts like "Off"
        string withUnit(string label) => unit.Length != 0 && double.TryParse(label, NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? $"{label} {unit}" : label;
    }

    private static string unitOf(ERDM_SensorUnit? unit)
    {
        if (unit is not ERDM_SensorUnit known || known == ERDM_SensorUnit.NONE)
            return string.Empty;
        try { return known.GetUnitSymbol() ?? string.Empty; }
        catch (NotImplementedException) { return string.Empty; } // a unit without a symbol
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
        else if (value is ushort and <= byte.MaxValue)
            show((byte)(ushort)value);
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
        // as an object of its own type: a conditional expression of both would always be the larger one
        object value = id;
        if (fieldType == typeof(ushort))
            value = (ushort)id;
        if (!await ParentRemoteDevice.SetParameter(parameter, value))
            return false;
        show(id);
        return true;
    }
}
