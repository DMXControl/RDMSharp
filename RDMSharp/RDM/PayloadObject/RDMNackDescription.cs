using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>NACK_DESCRIPTION (E1.20-2025): the text of a NACK reason, above all of a manufacturer specific one.</summary>
[DataTreeObject(ERDM_Parameter.NACK_DESCRIPTION, Command.ECommandDublicate.GetResponse)]
public class RDMNackDescription : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public RDMNackDescription(
        [DataTreeObjectParameter("nack_reason_number")] ushort nackReason = 0,
        [DataTreeObjectParameter("description")] string description = "")
    {
        NackReason = nackReason;
        if (description?.Length > 32)
            description = description.Substring(0, 32);
        Description = description ?? string.Empty;
    }

    [DataTreeObjectProperty("nack_reason_number", 0)]
    public ushort NackReason { get; private set; }
    [DataTreeObjectProperty("description", 1, "")]
    public string Description { get; private set; }

    public const int PDL_MIN = 2;
    public const int PDL_MAX = PDL_MIN + 32;

    public override string ToString() => $"0x{NackReason:X4}: {Description}";

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(NackReason));
        data.AddRange(Tools.ValueToData(Description, 32));
        return data.ToArray();
    }
}
