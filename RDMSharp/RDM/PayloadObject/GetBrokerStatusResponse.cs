using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

[DataTreeObject(ERDM_Parameter.BROKER_STATUS, Command.ECommandDublicate.GetResponse)]
public class GetBrokerStatusResponse : AbstractRDMPayloadObject
{
    public GetBrokerStatusResponse(
        bool setAllowed = default,
        ERDM_BrokerStatus brokerStatus = default)
    {
        this.SetAllowed = setAllowed;
        this.BrokerStatus = brokerStatus;
    }

    /// <summary>The parser gives the state as its number.</summary>
    [DataTreeObjectConstructor]
    public GetBrokerStatusResponse(
        [DataTreeObjectParameter("set_allowed")] bool setAllowed,
        [DataTreeObjectParameter("broker_state")] byte brokerStatus)
        : this(setAllowed, (ERDM_BrokerStatus)brokerStatus)
    {
    }
    [DataTreeObjectProperty("set_allowed", 0)]
    public bool SetAllowed { get; private set; }
    [DataTreeObjectProperty("broker_state", 1)]
    public ERDM_BrokerStatus BrokerStatus { get; private set; }
    public const int PDL = 0x02;

    public override string ToString()
    {
        return $"SetAllowed: {SetAllowed} - BrokerStatus: {BrokerStatus}";
    }

    public static GetBrokerStatusResponse FromMessage(RDMMessage msg)
    {
        RDMMessageInvalidException.ThrowIfInvalidPDL(msg, ERDM_Command.GET_COMMAND_RESPONSE, ERDM_Parameter.BROKER_STATUS, PDL);

        return FromPayloadData(msg.ParameterData);
    }
    public static GetBrokerStatusResponse FromPayloadData(byte[] data)
    {
        RDMMessageInvalidPDLException.ThrowIfInvalidPDL(data, PDL);

        var i = new GetBrokerStatusResponse(
            setAllowed: Tools.DataToBool(ref data),
            brokerStatus: Tools.DataToEnum<ERDM_BrokerStatus>(ref data));

        return i;
    }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(this.SetAllowed));
        data.AddRange(Tools.ValueToData(this.BrokerStatus));
        return data.ToArray();
    }
}