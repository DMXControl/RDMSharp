using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>The response to GET:FTC_TRANSFER_DOWNLOAD (E1.37-4): a packet of the file (TRANSFER_COMPLETE with the last one) with the CRC of the packet (0 if the responder does not generate it).</summary>
[DataTreeObject(ERDM_Parameter.FTC_TRANSFER_DOWNLOAD, Command.ECommandDublicate.GetResponse)]
public class FtcTransferDownloadResponse : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcTransferDownloadResponse(
        [DataTreeObjectParameter("response_status")] byte responseStatus,
        [DataTreeObjectParameter("response_data")] uint responseData,
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("data")] byte[] data,
        [DataTreeObjectParameter("packet_crc")] ushort packetCrc)
    {
        ResponseStatus = (ERDM_FtcResponseStatus)responseStatus;
        ResponseData = responseData;
        SessionId = sessionId;
        Data = data ?? Array.Empty<byte>();
        PacketCrc = packetCrc;
    }

    [DataTreeObjectProperty("response_status", 0)]
    public ERDM_FtcResponseStatus ResponseStatus { get; private set; }
    [DataTreeObjectProperty("response_data", 1)]
    public uint ResponseData { get; private set; }
    [DataTreeObjectProperty("session_id", 2)]
    public byte SessionId { get; private set; }
    [DataTreeObjectProperty("data", 3)]
    public byte[] Data { get; private set; }
    [DataTreeObjectProperty("packet_crc", 4)]
    public ushort PacketCrc { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData((byte)ResponseStatus));
        data.AddRange(Tools.ValueToData(ResponseData));
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Data);
        data.AddRange(Tools.ValueToData(PacketCrc));
        return data.ToArray();
    }
}
