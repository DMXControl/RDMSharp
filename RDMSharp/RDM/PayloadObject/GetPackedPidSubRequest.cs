using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.PayloadObject;

/// <summary>PACKED_PID_SUB (E1.20-2025) request: the value of one parameter of a range of sub-devices in one answer.</summary>
[DataTreeObject(ERDM_Parameter.PACKED_PID_SUB, Command.ECommandDublicate.GetRequest)]
public class GetPackedPidSubRequest : AbstractRDMPayloadObject
{
    /// <summary>The count that asks for all sub-devices from the first one on.</summary>
    public const ushort ALL_SUBDEVICES = 0xFFFF;

    [DataTreeObjectConstructor]
    public GetPackedPidSubRequest(
        [DataTreeObjectParameter("pid")] ushort pid,
        [DataTreeObjectParameter("index")] ushort index,
        [DataTreeObjectParameter("first_subdevice")] ushort firstSubDevice,
        [DataTreeObjectParameter("subdevice_count")] ushort subDeviceCount)
    {
        Pid = pid;
        Index = index;
        FirstSubDevice = firstSubDevice;
        SubDeviceCount = subDeviceCount;
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    /// <summary>The index of a parameter that has one (e.g. a sensor), else 0.</summary>
    [DataTreeObjectProperty("index", 1)]
    public ushort Index { get; private set; }
    [DataTreeObjectProperty("first_subdevice", 2)]
    public ushort FirstSubDevice { get; private set; }
    [DataTreeObjectProperty("subdevice_count", 3)]
    public ushort SubDeviceCount { get; private set; }

    public const int PDL = 8;

    public override string ToString() => $"0x{Pid:X4}[{Index}] sub-devices {FirstSubDevice}+{(SubDeviceCount == ALL_SUBDEVICES ? "all" : SubDeviceCount.ToString())}";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(Index));
        data.AddRange(Tools.ValueToData(FirstSubDevice));
        data.AddRange(Tools.ValueToData(SubDeviceCount));
        return data.ToArray();
    }
}
