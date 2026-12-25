using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.PayloadObject;

/// <summary>CONTROLLER_FLAG_SUPPORT (E1.20-2025): the flags of the controller the responder understands.</summary>
[DataTreeObject(ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, Command.ECommandDublicate.GetResponse)]
public class RDMControllerFlagSupport : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public RDMControllerFlagSupport(
        [DataTreeObjectParameter("controller_flags/unicode")] bool unicode,
        [DataTreeObjectParameter("controller_flags/hi_res_ack_timer_support")] bool hiResAckTimer)
    {
        Unicode = unicode;
        HiResAckTimer = hiResAckTimer;
    }

    /// <summary>Strings may be sent as UTF-8.</summary>
    [DataTreeObjectProperty("controller_flags/unicode", 0)]
    public bool Unicode { get; private set; }
    /// <summary>ACK_TIMER may be answered in steps of 1 ms (ACK_TIMER_HI_RES).</summary>
    [DataTreeObjectProperty("controller_flags/hi_res_ack_timer_support", 1)]
    public bool HiResAckTimer { get; private set; }

    public const int PDL = 1;

    public override string ToString() => $"Unicode: {Unicode}, Hi-Res ACK timer: {HiResAckTimer}";

    public override byte[] ToPayloadData() => new byte[] { (byte)((Unicode ? 0x01 : 0) | (HiResAckTimer ? 0x02 : 0)) };
}
