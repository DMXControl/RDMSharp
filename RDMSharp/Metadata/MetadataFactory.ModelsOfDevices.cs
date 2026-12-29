using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using RDMSharp.Metadata.JSON;
using RDMSharp.Metadata.JSON.OneOfTypes;
using RDMSharp.PayloadObject;

namespace RDMSharp.Metadata;

public static partial class MetadataFactory
{
    /// <summary>
    /// The model and the software version of the devices whose DEVICE_INFO is known. A message only carries the UID, but a manufacturer
    /// can use the same parameter for something else on another model.
    /// </summary>
    private static readonly ConcurrentDictionary<(UID UID, SubDevice SubDevice), (ushort DeviceModelID, uint SoftwareVersionID)> modelsOfDevices = new();

    /// <summary>
    /// Remembers the model of a device, so that its messages (<see cref="RDMMessage.Value"/>) are read with the defines of that model.
    /// The devices of this library do it on their own; a DEVICE_INFO read elsewhere can be added here.
    /// </summary>
    public static void SetModelOfDevice(UID uid, SubDevice subDevice, RDMDeviceInfo deviceInfo)
    {
        if (deviceInfo is not null)
            modelsOfDevices[(uid, subDevice)] = (deviceInfo.DeviceModelId, deviceInfo.SoftwareVersionId);
    }

    /// <summary>
    /// The bag of <paramref name="parameter"/> for a device, with its model if that is known. A sub-device whose own model is not known
    /// is taken for the model of its root.
    /// </summary>
    public static ParameterBag GetParameterBagOfDevice(ERDM_Parameter parameter, UID uid, SubDevice subDevice)
    {
        if (modelsOfDevices.TryGetValue((uid, subDevice), out var model) || modelsOfDevices.TryGetValue((uid, SubDevice.Root), out model))
            return new ParameterBag(parameter, uid.ManufacturerID, model.DeviceModelID, model.SoftwareVersionID);
        return new ParameterBag(parameter, uid.ManufacturerID);
    }

    /// <summary>
    /// The model is not known, and the defines of this manufacturer specific parameter tell different things depending on it (another
    /// name or other fields): any choice would be a guess. Other ranges or labels do not count, the data are read the same way.
    /// </summary>
    internal static bool DependsOnUnknownModel(ParameterBag parameter, ERDM_Command command)
    {
        if (parameter.DeviceModelID is not null || (ushort)parameter.PID < 0x8000 || ownDefineOf(parameter) is not null)
            return false;
        var defines = waitForDefines()[GetMetadataSchemaVersions().First()]
            .FindAll(d => d.PID == (ushort)parameter.PID && d.ManufacturerID == parameter.ManufacturerID);
        return dependsOnModel(defines, Tools.ConvertCommandDublicateToCommand(command));
    }

    internal static bool dependsOnModel(IReadOnlyCollection<MetadataJSONObjectDefine> defines, Command.ECommandDublicate commandType)
    {
        if (defines.Count < 2)
            return false;
        // several versions of the general define do not depend on the model
        var newestPerModel = defines.GroupBy(d => (d.DeviceModelID, d.SoftwareVersionID)).Select(g => g.MaxBy(d => d.Version)).ToList();
        var first = newestPerModel[0];
        return newestPerModel.Skip(1).Any(d => !string.Equals(d.Name, first.Name, StringComparison.OrdinalIgnoreCase)
            || !fieldsOf(d, commandType).SequenceEqual(fieldsOf(first, commandType)));
    }

    /// <summary>The types of the fields of a command, in their order.</summary>
    private static IEnumerable<Type> fieldsOf(MetadataJSONObjectDefine define, Command.ECommandDublicate commandType)
    {
        define.GetCommand(commandType, out Command? command);
        if (command is not Command value)
            return Array.Empty<Type>();
        OneOfTypes[] fields = value.ListOfFields ?? (value.SingleField is OneOfTypes single ? new[] { single } : Array.Empty<OneOfTypes>());
        return fields.Select(f => f.ObjectType?.GetType());
    }
}
