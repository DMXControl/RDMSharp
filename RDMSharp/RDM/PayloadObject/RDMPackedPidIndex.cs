using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.PayloadObject;

/// <summary>
/// PACKED_PID_INDEX (E1.20-2025): the parameter data of several indices of one parameter, from <see cref="FirstItem"/> on, one entry
/// each. A GET answers it, a SET sets each index to its entry.
/// </summary>
[DataTreeObject(ERDM_Parameter.PACKED_PID_INDEX, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.PACKED_PID_INDEX, Command.ECommandDublicate.SetRequest)]
public class RDMPackedPidIndex : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public RDMPackedPidIndex(
        [DataTreeObjectParameter("pid")] ushort pid,
        [DataTreeObjectParameter("first_item")] ushort firstItem,
        [DataTreeObjectParameter("entry_count")] byte entryCount,
        [DataTreeObjectParameter(ERDM_Parameter.PACKED_PID_INDEX, "entries", true)] params byte[][] entries)
    {
        Pid = pid;
        FirstItem = firstItem;
        Entries = entries ?? Array.Empty<byte[]>();
        EntryCount = entryCount;
    }
    public RDMPackedPidIndex(ushort pid, ushort firstItem, IReadOnlyList<byte[]> entries)
        : this(pid, firstItem, (byte)entries.Count, entries.ToArray())
    {
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    public ERDM_Parameter Parameter => (ERDM_Parameter)Pid;
    [DataTreeObjectProperty("first_item", 1)]
    public ushort FirstItem { get; private set; }
    [DataTreeObjectProperty("entry_count", 2)]
    public byte EntryCount { get; private set; }
    [DataTreeObjectProperty("entries/", 3)]
    public byte[][] Entries { get; private set; }

    public override string ToString() => $"0x{Pid:X4} items {FirstItem}+{Entries.Length}";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(FirstItem));
        data.Add((byte)Entries.Length);
        foreach (var entry in Entries)
        {
            data.Add((byte)entry.Length);
            data.AddRange(entry);
        }
        return data.ToArray();
    }
}
