using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>
/// ENUM_LABEL (E1.20-2025): the label of one value of a parameter of the data type ENUMERATION and the highest value that has one.
/// </summary>
[DataTreeObject(ERDM_Parameter.ENUM_LABEL, Command.ECommandDublicate.GetResponse)]
public class RDMEnumLabel : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public RDMEnumLabel(
        [DataTreeObjectParameter("pid")] ushort pid = 0,
        [DataTreeObjectParameter("enum_index")] uint enumIndex = 0,
        [DataTreeObjectParameter("enum_index_maximum")] uint enumIndexMaximum = 0,
        [DataTreeObjectParameter("description")] string description = "")
    {
        Pid = pid;
        EnumIndex = enumIndex;
        EnumIndexMaximum = enumIndexMaximum;
        if (description?.Length > 32)
            description = description.Substring(0, 32);
        Description = description ?? string.Empty;
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    [DataTreeObjectProperty("enum_index", 1)]
    public uint EnumIndex { get; private set; }
    [DataTreeObjectProperty("enum_index_maximum", 2)]
    public uint EnumIndexMaximum { get; private set; }
    [DataTreeObjectProperty("description", 3, "")]
    public string Description { get; private set; }

    public const int PDL_MIN = 10;
    public const int PDL_MAX = PDL_MIN + 32;

    public override string ToString() => $"0x{Pid:X4} [{EnumIndex}/{EnumIndexMaximum}]: {Description}";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(EnumIndex));
        data.AddRange(Tools.ValueToData(EnumIndexMaximum));
        data.AddRange(Tools.ValueToData(Description, 32));
        return data.ToArray();
    }
}
