using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>The response to GET/SET:FTC_TRANSFER_UPLOAD (E1.37-4): the status and the next offset the responder expects.</summary>
[DataTreeObject(ERDM_Parameter.FTC_TRANSFER_UPLOAD, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.FTC_TRANSFER_UPLOAD, Command.ECommandDublicate.SetResponse)]
public class FtcTransferUploadResponse : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcTransferUploadResponse(
        [DataTreeObjectParameter("response_status")] byte responseStatus,
        [DataTreeObjectParameter("response_data")] uint responseData,
        [DataTreeObjectParameter("data_offset")] uint dataOffset)
    {
        ResponseStatus = (ERDM_FtcResponseStatus)responseStatus;
        ResponseData = responseData;
        DataOffset = dataOffset;
    }

    [DataTreeObjectProperty("response_status", 0)]
    public ERDM_FtcResponseStatus ResponseStatus { get; private set; }
    [DataTreeObjectProperty("response_data", 1)]
    public uint ResponseData { get; private set; }
    [DataTreeObjectProperty("data_offset", 2)]
    public uint DataOffset { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData((byte)ResponseStatus));
        data.AddRange(Tools.ValueToData(ResponseData));
        data.AddRange(Tools.ValueToData(DataOffset));
        return data.ToArray();
    }
}
