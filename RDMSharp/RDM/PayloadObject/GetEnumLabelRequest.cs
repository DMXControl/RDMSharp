using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>ENUM_LABEL (E1.20-2025) request: the label of value <see cref="EnumIndex"/> of parameter <see cref="Pid"/>.</summary>
[DataTreeObject(ERDM_Parameter.ENUM_LABEL, Command.ECommandDublicate.GetRequest)]
public class GetEnumLabelRequest : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public GetEnumLabelRequest(
        [DataTreeObjectParameter("pid")] ushort pid = 0,
        [DataTreeObjectParameter("enum_index")] uint enumIndex = 0)
    {
        Pid = pid;
        EnumIndex = enumIndex;
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    [DataTreeObjectProperty("enum_index", 1)]
    public uint EnumIndex { get; private set; }

    public const int PDL = 6;

    public override string ToString() => $"0x{Pid:X4} [{EnumIndex}]";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(EnumIndex));
        return data.ToArray();
    }
}
