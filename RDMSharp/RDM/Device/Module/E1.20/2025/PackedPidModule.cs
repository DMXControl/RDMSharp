using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON.OneOfTypes;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// PACKED_PID_SUB and PACKED_PID_INDEX (E1.20-2025): one parameter of many sub-devices, or many indices of one parameter, in one
/// message. A generated device answers them by asking its (sub-)devices one after the other, as far as the answer has room.
/// </summary>
public sealed class PackedPidModule : AbstractParameterIDModule
{
    private const string _moduleName = "PackedPid";
    private const string _moduleDisplayName = "Packed PIDs";

    /// <summary>The most parameter data of one answer.</summary>
    public const int MAX_PDL = 231;

    public override string DisplayName => _moduleDisplayName;

    /// <summary>A generated device that supports <paramref name="sub"/> (PACKED_PID_SUB) and <paramref name="index"/> (PACKED_PID_INDEX).</summary>
    public PackedPidModule(bool sub = true, bool index = true) : base(
        _moduleName,
        parameters(sub, index))
    {
    }
    public PackedPidModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        ERDM_Parameter.PACKED_PID_SUB, ERDM_Parameter.PACKED_PID_INDEX)
    {
    }
    private static ERDM_Parameter[] parameters(bool sub, bool index)
    {
        var list = new List<ERDM_Parameter>();
        if (sub)
            list.Add(ERDM_Parameter.PACKED_PID_SUB);
        if (index)
            list.Add(ERDM_Parameter.PACKED_PID_INDEX);
        if (list.Count == 0)
            throw new ArgumentException("At least one of the packed PIDs");
        return list.ToArray();
    }

    /// <summary>
    /// These are never packed by a generated device: the packed PIDs themselves, the queue (a GET takes a message out of it) and the
    /// discovery. Which a remote device packs, it says in SUPPORTED_PARAMETERS_ENHANCED.
    /// </summary>
    public static bool IsPackable(ERDM_Parameter parameter)
        => parameter != ERDM_Parameter.PACKED_PID_SUB && parameter != ERDM_Parameter.PACKED_PID_INDEX
        && parameter != ERDM_Parameter.QUEUED_MESSAGE && parameter != ERDM_Parameter.STATUS_MESSAGES
        && parameter != ERDM_Parameter.DISC_UNIQUE_BRANCH && parameter != ERDM_Parameter.DISC_MUTE && parameter != ERDM_Parameter.DISC_UN_MUTE;

    #region Remote
    /// <summary>
    /// GET of <paramref name="parameter"/> (with <paramref name="index"/> if it has one) of the sub-devices from <paramref name="first"/> on;
    /// <c>null</c> if the device does not answer it. The device may answer fewer than asked for, as many as fit in one message.
    /// </summary>
    public async Task<RDMPackedPidSub> GetSubDevices(ERDM_Parameter parameter, ushort index = 0, ushort first = 1, ushort count = GetPackedPidSubRequest.ALL_SUBDEVICES)
    {
        if (ParentRemoteDevice is null)
            return null;
        return await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_SUB,
            new GetPackedPidSubRequest((ushort)parameter, index, first, count)) as RDMPackedPidSub;
    }
    /// <summary>SET of <paramref name="parameter"/> of several sub-devices, each with its own parameter data.</summary>
    public async Task<bool> SetSubDevices(ERDM_Parameter parameter, ushort index, params RDMPackedPidSubEntry[] entries)
    {
        if (ParentRemoteDevice is null)
            return false;
        return await ParentRemoteDevice.SetParameter(ERDM_Parameter.PACKED_PID_SUB, new RDMPackedPidSub((ushort)parameter, index, entries));
    }
    /// <summary>
    /// GET of the indices of <paramref name="parameter"/> from <paramref name="first"/> on; <c>null</c> if the device does not answer it.
    /// The device may answer fewer than asked for, as many as fit in one message.
    /// </summary>
    public async Task<RDMPackedPidIndex> GetIndices(ERDM_Parameter parameter, ushort first, ushort count = GetPackedPidIndexRequest.ALL_DATA)
    {
        if (ParentRemoteDevice is null)
            return null;
        return await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_INDEX,
            new GetPackedPidIndexRequest((ushort)parameter, first, count)) as RDMPackedPidIndex;
    }
    /// <summary>SET of several indices of <paramref name="parameter"/> from <paramref name="first"/> on, each entry the parameter data of one.</summary>
    public async Task<bool> SetIndices(ERDM_Parameter parameter, ushort first, IReadOnlyList<byte[]> entries)
    {
        if (ParentRemoteDevice is null)
            return false;
        return await ParentRemoteDevice.SetParameter(ERDM_Parameter.PACKED_PID_INDEX, new RDMPackedPidIndex((ushort)parameter, first, entries));
    }
    /// <summary>The parsed value of an entry: the parameter data of a GET response of <paramref name="parameter"/>.</summary>
    public object Parse(ERDM_Parameter parameter, byte[] parameterData)
    {
        var bag = ParentRemoteDevice is AbstractRemoteRDMDevice remote && remote.DeviceInfo is RDMDeviceInfo info
            ? new ParameterBag(parameter, remote.UID.ManufacturerID, info.DeviceModelId, info.SoftwareVersionId)
            : new ParameterBag(parameter);
        var define = MetadataFactory.GetDefine(bag);
        return MetadataFactory.ParseDataToPayload(define, Metadata.JSON.Command.ECommandDublicate.GetResponse, parameterData).ParsedObject;
    }
    #endregion

    #region Generated
    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && SupportedParameters.Contains(parameter)
            && (command == ERDM_Command.GET_COMMAND || command == ERDM_Command.SET_COMMAND))
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.PACKED_PID_SUB && SupportedParameters.Contains(message.Parameter))
            return message.Command == ERDM_Command.GET_COMMAND ? getSub(message) : setSub(message);
        if (message.Parameter == ERDM_Parameter.PACKED_PID_INDEX && SupportedParameters.Contains(message.Parameter))
            return message.Command == ERDM_Command.GET_COMMAND ? getIndex(message) : setIndex(message);
        return base.handleRequest(message);
    }

    private IEnumerable<AbstractGeneratedRDMDevice> devicesFrom(ushort first, ushort count)
    {
        // the sub-devices of a device hold the root itself as well
        var all = new List<AbstractGeneratedRDMDevice> { ParentGeneratedDevice };
        all.AddRange(ParentGeneratedDevice.SubDevices?.OfType<AbstractGeneratedRDMDevice>().Where(d => d != ParentGeneratedDevice) ?? Enumerable.Empty<AbstractGeneratedRDMDevice>());
        return all.Where(d => d.Subdevice.ID >= first && (count == GetPackedPidSubRequest.ALL_SUBDEVICES || d.Subdevice.ID < first + count))
            .OrderBy(d => d.Subdevice.ID);
    }

    private RDMMessage getSub(RDMMessage message)
    {
        if (message.Value is not GetPackedPidSubRequest request)
            return response(message, ERDM_NackReason.FORMAT_ERROR);
        var parameter = (ERDM_Parameter)request.Pid;
        if (!isPackableHere(parameter))
            return response(message, ERDM_NackReason.NR_PACKING_NOT_SUPPORTED);
        if (request.SubDeviceCount == 0)
            return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
        byte[] indexData = this.indexData(parameter, request.Index);
        var entries = new List<RDMPackedPidSubEntry>();
        int size = 4;
        foreach (var device in devicesFrom(request.FirstSubDevice, request.SubDeviceCount))
        {
            var answer = device.ProcessPackedRequest(inner(message, device.Subdevice, parameter, ERDM_Command.GET_COMMAND, indexData));
            // E1.20-2025 10.4.7: one reply that would be a NACK makes the whole list a NACK
            if (answer is null || answer.ResponseType != ERDM_ResponseType.ACK)
                return response(message, ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION);
            byte[] pd = answer.ParameterData ?? Array.Empty<byte>();
            if (size + 3 + pd.Length > MAX_PDL)
                break; // the controller asks again from the next sub-device on
            size += 3 + pd.Length;
            entries.Add(new RDMPackedPidSubEntry(device.Subdevice.ID, pd));
        }
        if (entries.Count == 0)
            return response(message, ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE);
        var result = response(message);
        result.ParameterData = new RDMPackedPidSub(request.Pid, request.Index, entries.ToArray()).ToPayloadData();
        return result;
    }

    private RDMMessage setSub(RDMMessage message)
    {
        if (message.Value is not RDMPackedPidSub request)
            return response(message, ERDM_NackReason.FORMAT_ERROR);
        var parameter = (ERDM_Parameter)request.Pid;
        if (!isPackableHere(parameter))
            return response(message, ERDM_NackReason.NR_PACKING_NOT_SUPPORTED);
        var devices = devicesFrom(0, GetPackedPidSubRequest.ALL_SUBDEVICES).ToDictionary(d => d.Subdevice.ID);
        // E1.20-2025 10.4.7: if one entry would be a NACK, none is acted on: every entry is checked first
        var targets = new List<(AbstractGeneratedRDMDevice Device, byte[] Data)>();
        foreach (var entry in request.Entries)
        {
            if (!devices.TryGetValue(entry.SubDevice, out var device) || !canSet(device, parameter, entry.ParameterData))
                return response(message, ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION);
            targets.Add((device, entry.ParameterData));
        }
        return applySets(message, parameter, targets);
    }

    private RDMMessage getIndex(RDMMessage message)
    {
        if (message.Value is not GetPackedPidIndexRequest request)
            return response(message, ERDM_NackReason.FORMAT_ERROR);
        var parameter = (ERDM_Parameter)request.Pid;
        if (!isPackableHere(parameter) || !hasIndex(parameter))
            return response(message, ERDM_NackReason.NR_PACKING_NOT_SUPPORTED);
        if (request.ItemCount == 0)
            return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
        var entries = new List<byte[]>();
        int size = 5;
        bool all = request.ItemCount == GetPackedPidIndexRequest.ALL_DATA;
        // an index wider than the index field of the parameter (e.g. 256 for a sensor number) is no index of it
        int maximumIndex = indexMaximum(parameter);
        if (request.FirstItem > maximumIndex)
            return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
        int last = all ? maximumIndex : Math.Min(maximumIndex, request.FirstItem + request.ItemCount - 1);
        for (int item = request.FirstItem; item <= last && entries.Count < byte.MaxValue; item++)
        {
            var answer = ParentGeneratedDevice.ProcessPackedRequest(inner(message, ParentGeneratedDevice.Subdevice, parameter, ERDM_Command.GET_COMMAND, indexData(parameter, (ushort)item)));
            if (answer is null || answer.ResponseType != ERDM_ResponseType.ACK)
            {
                // E1.20-2025 10.4.8: a requested index that would be a NACK makes the whole list a NACK; asked for all, the first
                // index without a value is the end of the data
                if (!all || entries.Count == 0)
                    return response(message, ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION);
                break;
            }
            byte[] pd = answer.ParameterData ?? Array.Empty<byte>();
            if (size + 1 + pd.Length > MAX_PDL)
                break; // the controller asks again from the next index on
            size += 1 + pd.Length;
            entries.Add(pd);
        }
        if (entries.Count == 0)
            return response(message, ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION);
        var result = response(message);
        result.ParameterData = new RDMPackedPidIndex(request.Pid, request.FirstItem, entries).ToPayloadData();
        return result;
    }

    private RDMMessage setIndex(RDMMessage message)
    {
        if (message.Value is not RDMPackedPidIndex request)
            return response(message, ERDM_NackReason.FORMAT_ERROR);
        var parameter = (ERDM_Parameter)request.Pid;
        if (!isPackableHere(parameter))
            return response(message, ERDM_NackReason.NR_PACKING_NOT_SUPPORTED);
        if (request.EntryCount != request.Entries.Length)
            return response(message, ERDM_NackReason.FORMAT_ERROR);
        // E1.20-2025 10.4.8: if one entry would be a NACK, none is acted on: every entry is checked first
        if (request.Entries.Any(entry => !canSet(ParentGeneratedDevice, parameter, entry)))
            return response(message, ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION);
        return applySets(message, parameter, request.Entries.Select(entry => (ParentGeneratedDevice, entry)).ToList());
    }

    /// <summary>The parameter may be packed (Table A-3) and the device supports it.</summary>
    private bool isPackableHere(ERDM_Parameter parameter)
        => IsPackable(parameter) && ParentGeneratedDevice.Parameters.Contains(parameter);

    /// <summary>
    /// What can be checked of a SET before it is done: the device supports the parameter, the parameter has a SET and the data fits its
    /// define. A device that refuses the value itself (its own range) is only seen when the SET is done.
    /// </summary>
    private static bool canSet(AbstractGeneratedRDMDevice device, ERDM_Parameter parameter, byte[] data)
    {
        if (!device.Parameters.Contains(parameter))
            return false;
        try
        {
            var define = MetadataFactory.GetDefine(new ParameterBag(parameter, device.UID.ManufacturerID, device.DeviceModelID, device.SoftwareVersionID));
            if (define is null || !define.SetRequest.HasValue)
                return false;
            return MetadataFactory.ValidatePayload(define, Metadata.JSON.Command.ECommandDublicate.SetRequest, data, out _) == EPayloadValidation.Valid;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Does the checked SETs one after the other. A device that still refuses one (its own range) ends the list with the transaction NACK,
    /// and the entries done before are taken back: none of the list is acted on (E1.20-2025 10.4.7, 10.4.8).
    /// </summary>
    private static RDMMessage applySets(RDMMessage message, ERDM_Parameter parameter, IReadOnlyList<(AbstractGeneratedRDMDevice Device, byte[] Data)> targets)
    {
        var before = new List<(AbstractGeneratedRDMDevice Device, bool Had, object Value)>();
        foreach (var device in targets.Select(t => t.Device).Distinct())
        {
            bool had = device.TryGetParameterValue(parameter, out object value);
            // an indexed parameter keeps its values in one dictionary, which a SET changes in place
            if (value is ConcurrentDictionary<object, object> dict)
                value = new ConcurrentDictionary<object, object>(dict);
            before.Add((device, had, value));
        }
        foreach (var (device, data) in targets)
        {
            var answer = device.ProcessPackedRequest(inner(message, device.Subdevice, parameter, ERDM_Command.SET_COMMAND, data));
            if (answer?.ResponseType != ERDM_ResponseType.ACK)
            {
                foreach (var (touched, had, value) in before)
                    touched.setParameterValue(parameter, had ? value : null);
                return response(message, ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION);
            }
        }
        return response(message);
    }

    private static RDMMessage inner(RDMMessage outer, SubDevice subDevice, ERDM_Parameter parameter, ERDM_Command command, byte[] data)
        => new RDMMessage
        {
            SourceUID = outer.SourceUID,
            DestUID = outer.DestUID,
            SubDevice = subDevice,
            Parameter = parameter,
            Command = command,
            ParameterData = data ?? Array.Empty<byte>(),
            ControllerFlags_or_MessageCounter = outer.ControllerFlags_or_MessageCounter, // e.g. UTF-8 strings for this controller
        };

    private IIntegerType indexType(ERDM_Parameter parameter) => indexType(ParentGeneratedDevice, parameter);
    private static IIntegerType indexType(AbstractGeneratedRDMDevice device, ERDM_Parameter parameter)
    {
        try
        {
            var define = MetadataFactory.GetDefine(new ParameterBag(parameter, device.UID.ManufacturerID, device.DeviceModelID, device.SoftwareVersionID));
            if (define?.GetRequest is not Metadata.JSON.Command command || command.GetIsEmpty())
                return null;
            var fields = command.GetRequiredProperties();
            return fields.Length == 1 ? fields[0] as IIntegerType : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
    private bool hasIndex(ERDM_Parameter parameter) => indexType(parameter) is not null;

    /// <summary>
    /// What a generated device with this module says in SUPPORTED_PARAMETERS_ENHANCED about packing <paramref name="parameter"/>: PACKED_PID_SUB
    /// for every packable parameter, PACKED_PID_INDEX for those with one index; each for the commands the parameter has.
    /// </summary>
    /// <remarks>
    /// <paramref name="device"/> is given: the module that lists the parameters may come before this one, which then has no device yet.
    /// </remarks>
    internal (bool SubGet, bool SubSet, bool IndexGet, bool IndexSet) PackedSupport(AbstractGeneratedRDMDevice device, ERDM_Parameter parameter, bool get, bool set)
    {
        if (!IsPackable(parameter))
            return default;
        bool sub = SupportedParameters.Contains(ERDM_Parameter.PACKED_PID_SUB);
        bool index = SupportedParameters.Contains(ERDM_Parameter.PACKED_PID_INDEX) && indexType(device, parameter) is not null;
        return (sub && get, sub && set, index && get, index && set);
    }

    /// <summary>The largest index the index field of <paramref name="parameter"/> can hold.</summary>
    private int indexMaximum(ERDM_Parameter parameter)
        => indexType(parameter) is IIntegerType type
            ? type.Type switch
            {
                EIntegerType.UInt8 => byte.MaxValue,
                EIntegerType.Int8 => sbyte.MaxValue,
                EIntegerType.Int16 => short.MaxValue,
                _ => ushort.MaxValue,
            }
            : ushort.MaxValue;

    /// <summary>The request data of a GET of <paramref name="parameter"/> for <paramref name="index"/>: as wide as its index, none if it has none.</summary>
    private byte[] indexData(ERDM_Parameter parameter, ushort index)
    {
        if (indexType(parameter) is not IIntegerType type)
            return Array.Empty<byte>();
        return type.Type switch
        {
            EIntegerType.UInt8 or EIntegerType.Int8 => new[] { (byte)index },
            EIntegerType.UInt16 or EIntegerType.Int16 => Tools.ValueToData(index),
            EIntegerType.UInt32 or EIntegerType.Int32 => Tools.ValueToData((uint)index),
            _ => Tools.ValueToData(index),
        };
    }
    #endregion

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
