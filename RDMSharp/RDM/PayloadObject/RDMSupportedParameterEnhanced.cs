using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>
/// One entry of SUPPORTED_PARAMETERS_ENHANCED (E1.20-2025): a parameter and the commands the device supports for it.
/// </summary>
[DataTreeObject(ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED, Command.ECommandDublicate.GetResponse, true, "pids")]
public class RDMSupportedParameterEnhanced : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public RDMSupportedParameterEnhanced(
        [DataTreeObjectParameter("pid")] ushort pid,
        [DataTreeObjectParameter("pid_support/get_supported")] bool getSupported,
        [DataTreeObjectParameter("pid_support/set_supported")] bool setSupported,
        [DataTreeObjectParameter("pid_support/packed_pid_sub_get_supported")] bool packedPidSubGetSupported,
        [DataTreeObjectParameter("pid_support/packed_pid_sub_set_supported")] bool packedPidSubSetSupported,
        [DataTreeObjectParameter("pid_support/packed_pid_index_get_supported")] bool packedPidIndexGetSupported,
        [DataTreeObjectParameter("pid_support/packed_pid_index_set_supported")] bool packedPidIndexSetSupported)
    {
        Pid = pid;
        GetSupported = getSupported;
        SetSupported = setSupported;
        PackedPidSubGetSupported = packedPidSubGetSupported;
        PackedPidSubSetSupported = packedPidSubSetSupported;
        PackedPidIndexGetSupported = packedPidIndexGetSupported;
        PackedPidIndexSetSupported = packedPidIndexSetSupported;
    }
    public RDMSupportedParameterEnhanced(ERDM_Parameter parameter, bool getSupported, bool setSupported)
        : this((ushort)parameter, getSupported, setSupported, false, false, false, false)
    {
    }

    [DataTreeObjectProperty("pid", 0)]
    public ushort Pid { get; private set; }
    public ERDM_Parameter Parameter => (ERDM_Parameter)Pid;
    [DataTreeObjectProperty("pid_support/get_supported", 0)]
    public bool GetSupported { get; private set; }
    [DataTreeObjectProperty("pid_support/set_supported", 1)]
    public bool SetSupported { get; private set; }
    [DataTreeObjectProperty("pid_support/packed_pid_sub_get_supported", 2)]
    public bool PackedPidSubGetSupported { get; private set; }
    [DataTreeObjectProperty("pid_support/packed_pid_sub_set_supported", 3)]
    public bool PackedPidSubSetSupported { get; private set; }
    [DataTreeObjectProperty("pid_support/packed_pid_index_get_supported", 4)]
    public bool PackedPidIndexGetSupported { get; private set; }
    [DataTreeObjectProperty("pid_support/packed_pid_index_set_supported", 5)]
    public bool PackedPidIndexSetSupported { get; private set; }

    public const int PDL = 4;

    public override string ToString() => $"0x{Pid:X4}{(GetSupported ? " GET" : "")}{(SetSupported ? " SET" : "")}";

    public override byte[] ToPayloadData()
    {
        ushort flags = (ushort)((GetSupported ? 0x01 : 0) | (SetSupported ? 0x02 : 0)
            | (PackedPidSubGetSupported ? 0x04 : 0) | (PackedPidSubSetSupported ? 0x08 : 0)
            | (PackedPidIndexGetSupported ? 0x10 : 0) | (PackedPidIndexSetSupported ? 0x20 : 0));
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(Pid));
        data.AddRange(Tools.ValueToData(flags));
        return data.ToArray();
    }
}
