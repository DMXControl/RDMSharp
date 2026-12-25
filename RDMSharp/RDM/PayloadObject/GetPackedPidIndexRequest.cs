using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.PayloadObject;

/// <summary>PACKED_PID_INDEX (E1.20-2025) request: the values of a range of indices of one parameter in one answer.</summary>
[DataTreeObject(ERDM_Parameter.PACKED_PID_INDEX, Command.ECommandDublicate.GetRequest)]
public class GetPackedPidIndexRequest : AbstractRDMPayloadObject
{
    /// <summary>The count that asks for all indices from the first one on.</summary>
    public const ushort ALL_DATA = 0xFFFF;

    [DataTreeObjectConstructor]
    public GetPackedPidIndexRequest(
        [DataTreeObjectParameter("pid")] ushort pid,
        [DataTreeObjectParameter("first_item")] ushort firstItem,
        [DataTreeObjectParameter("item_count")] ushort itemCount)
    {
        Pid = pid;
        FirstItem = firstItem;
        ItemCount = itemCount;
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    [DataTreeObjectProperty("first_item", 1)]
    public ushort FirstItem { get; private set; }
    [DataTreeObjectProperty("item_count", 2)]
    public ushort ItemCount { get; private set; }

    public const int PDL = 6;

    public override string ToString() => $"0x{Pid:X4} items {FirstItem}+{(ItemCount == ALL_DATA ? "all" : ItemCount.ToString())}";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(FirstItem));
        data.AddRange(Tools.ValueToData(ItemCount));
        return data.ToArray();
    }
}
