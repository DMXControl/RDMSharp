using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Text;

namespace RDMSharp.PayloadObject;

/// <summary>
/// SELFTEST_ENHANCED (E1.20-2025): the state of each self test. The PID of a manufacturer specific parameter that lists the meanings of
/// the manufacturer specific result codes (0 without), then 6 octets per self test.
/// </summary>
[DataTreeObject(ERDM_Parameter.SELFTEST_ENHANCED, Command.ECommandDublicate.GetResponse)]
public class GetSelfTestEnhancedResponse : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public GetSelfTestEnhancedResponse(
        [DataTreeObjectParameter("pid")] ushort resultCodesParameter = 0,
        [DataTreeObjectParameter("pids")] params SelfTestEnhancedEntry[] selfTests)
    {
        this.ResultCodesParameter = resultCodesParameter;
        this.SelfTests = selfTests ?? Array.Empty<SelfTestEnhancedEntry>();
    }

    /// <summary>The manufacturer specific PID that lists the meanings of the result codes, 0 without.</summary>
    [DataTreeObjectProperty("pid", 0)]
    public ushort ResultCodesParameter { get; private set; }

    [DataTreeObjectProperty("pids/", 1)]
    public SelfTestEnhancedEntry[] SelfTests { get; private set; }

    public const int PDL_MIN = 2;
    public const int PDL_MAX = 2 + 37 * SelfTestEnhancedEntry.PDL;

    public override string ToString()
    {
        StringBuilder b = new StringBuilder();
        b.AppendLine("GetSelfTestEnhancedResponse");
        b.AppendLine($"ResultCodesParameter: 0x{ResultCodesParameter:X4}");
        foreach (var selfTest in SelfTests)
            b.AppendLine(selfTest.ToString());
        return b.ToString();
    }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(this.ResultCodesParameter));
        foreach (var selfTest in SelfTests)
            data.AddRange(selfTest.ToPayloadData());
        return data.ToArray();
    }
}
