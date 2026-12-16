using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>The response to SET:FTC_CANCEL (E1.37-4): the status and its data.</summary>
[DataTreeObject(ERDM_Parameter.FTC_CANCEL, Command.ECommandDublicate.SetResponse)]
public class FtcStatusResponse : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcStatusResponse(
        [DataTreeObjectParameter("response_status")] byte responseStatus,
        [DataTreeObjectParameter("response_data")] uint responseData)
    {
        ResponseStatus = (ERDM_FtcResponseStatus)responseStatus;
        ResponseData = responseData;
    }

    [DataTreeObjectProperty("response_status", 0)]
    public ERDM_FtcResponseStatus ResponseStatus { get; private set; }
    [DataTreeObjectProperty("response_data", 1)]
    public uint ResponseData { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData((byte)ResponseStatus));
        data.AddRange(Tools.ValueToData(ResponseData));
        return data.ToArray();
    }
}
