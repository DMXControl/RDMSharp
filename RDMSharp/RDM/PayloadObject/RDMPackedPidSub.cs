using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.PayloadObject;

/// <summary>One sub-device of <see cref="RDMPackedPidSub"/>: its number and the parameter data of the packed parameter.</summary>
public class RDMPackedPidSubEntry
{
    [DataTreeObjectConstructor]
    public RDMPackedPidSubEntry(
        [DataTreeObjectParameter("subdevice")] ushort subDevice,
        [DataTreeObjectParameter("subdevice_entry")] byte[] parameterData)
    {
        SubDevice = subDevice;
        ParameterData = parameterData ?? Array.Empty<byte>();
    }

    [DataTreeObjectProperty("subdevice", 0)]
    public ushort SubDevice { get; private set; }
    [DataTreeObjectProperty("subdevice_entry", 1)]
    public byte[] ParameterData { get; private set; }

    public override string ToString() => $"{SubDevice}: {Convert.ToHexString(ParameterData)}";
}

/// <summary>
/// PACKED_PID_SUB (E1.20-2025): the parameter data of one parameter (and index) of several sub-devices, one entry each. A GET answers
/// it, a SET sets each sub-device to its entry.
/// </summary>
[DataTreeObject(ERDM_Parameter.PACKED_PID_SUB, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.PACKED_PID_SUB, Command.ECommandDublicate.SetRequest)]
public class RDMPackedPidSub : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public RDMPackedPidSub(
        [DataTreeObjectParameter("pid")] ushort pid,
        [DataTreeObjectParameter("index")] ushort index,
        [DataTreeObjectParameter(ERDM_Parameter.PACKED_PID_SUB, "entries", true)] params RDMPackedPidSubEntry[] entries)
    {
        Pid = pid;
        Index = index;
        Entries = entries ?? Array.Empty<RDMPackedPidSubEntry>();
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    public ERDM_Parameter Parameter => (ERDM_Parameter)Pid;
    [DataTreeObjectProperty("index", 1)]
    public ushort Index { get; private set; }
    [DataTreeObjectProperty("entries/", 2)]
    public RDMPackedPidSubEntry[] Entries { get; private set; }

    public override string ToString() => $"0x{Pid:X4}[{Index}] {Entries.Length} sub-devices";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(Index));
        foreach (var entry in Entries)
        {
            data.AddRange(Tools.ValueToData(entry.SubDevice));
            data.Add((byte)entry.ParameterData.Length);
            data.AddRange(entry.ParameterData);
        }
        return data.ToArray();
    }
}
