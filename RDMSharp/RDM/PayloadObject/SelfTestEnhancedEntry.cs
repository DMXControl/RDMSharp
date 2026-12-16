using RDMSharp.Metadata;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>One self test of SELFTEST_ENHANCED: its number, its status, what it can and does, and its result code.</summary>
public class SelfTestEnhancedEntry : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public SelfTestEnhancedEntry(
        [DataTreeObjectParameter("self_test_num")] byte selfTestNumber,
        [DataTreeObjectParameter("self_test_status")] byte status,
        [DataTreeObjectParameter("self_test_capability/auto_termitates")] bool autoTerminates,
        [DataTreeObjectParameter("self_test_capability/dmx512_start_code_operation_restricted")] bool dmxRestricted,
        [DataTreeObjectParameter("self_test_capability/rdm_operation_restricted")] bool rdmRestricted,
        [DataTreeObjectParameter("self_test_capability/self_test_all_ignores_individual_test_auto_terminate_flag")] bool selfTestAllIgnoresAutoTerminate,
        [DataTreeObjectParameter("self_test_capability/manufacturer_specific_result_codes_available")] bool manufacturerResultCodes,
        [DataTreeObjectParameter("self_test_capability/status_messages_generated")] bool statusMessages,
        [DataTreeObjectParameter("result_code")] ushort resultCode)
    {
        SelfTestNumber = selfTestNumber;
        Status = status;
        AutoTerminates = autoTerminates;
        DmxRestricted = dmxRestricted;
        RdmRestricted = rdmRestricted;
        SelfTestAllIgnoresAutoTerminate = selfTestAllIgnoresAutoTerminate;
        ManufacturerResultCodes = manufacturerResultCodes;
        StatusMessages = statusMessages;
        ResultCode = resultCode;
    }

    [DataTreeObjectProperty("self_test_num", 0)]
    public byte SelfTestNumber { get; private set; }
    /// <summary>The status of the self test as the device gives it.</summary>
    [DataTreeObjectProperty("self_test_status", 1)]
    public byte Status { get; private set; }
    /// <summary>The self test ends by itself.</summary>
    [DataTreeObjectProperty("self_test_capability/auto_termitates", 0)]
    public bool AutoTerminates { get; private set; }
    /// <summary>DMX512 is not processed while the self test runs.</summary>
    [DataTreeObjectProperty("self_test_capability/dmx512_start_code_operation_restricted", 1)]
    public bool DmxRestricted { get; private set; }
    /// <summary>RDM is restricted while the self test runs.</summary>
    [DataTreeObjectProperty("self_test_capability/rdm_operation_restricted", 2)]
    public bool RdmRestricted { get; private set; }
    [DataTreeObjectProperty("self_test_capability/self_test_all_ignores_individual_test_auto_terminate_flag", 3)]
    public bool SelfTestAllIgnoresAutoTerminate { get; private set; }
    /// <summary>The device lists the meanings of its result codes in a manufacturer specific parameter.</summary>
    [DataTreeObjectProperty("self_test_capability/manufacturer_specific_result_codes_available", 4)]
    public bool ManufacturerResultCodes { get; private set; }
    /// <summary>The self test reports by status messages.</summary>
    [DataTreeObjectProperty("self_test_capability/status_messages_generated", 5)]
    public bool StatusMessages { get; private set; }
    [DataTreeObjectProperty("result_code", 3)]
    public ushort ResultCode { get; private set; }

    public const int PDL = 6;

    private ushort capability => (ushort)((AutoTerminates ? 0x01 : 0) | (DmxRestricted ? 0x02 : 0) | (RdmRestricted ? 0x04 : 0)
        | (SelfTestAllIgnoresAutoTerminate ? 0x08 : 0) | (ManufacturerResultCodes ? 0x10 : 0) | (StatusMessages ? 0x20 : 0));

    public override string ToString()
    {
        return $"SelfTest: {SelfTestNumber} Status: {Status} Capability: 0x{capability:X4} ResultCode: 0x{ResultCode:X4}";
    }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(SelfTestNumber));
        data.AddRange(Tools.ValueToData(Status));
        data.AddRange(Tools.ValueToData(capability));
        data.AddRange(Tools.ValueToData(ResultCode));
        return data.ToArray();
    }
}
