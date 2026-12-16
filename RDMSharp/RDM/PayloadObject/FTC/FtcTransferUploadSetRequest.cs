using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>SET:FTC_TRANSFER_UPLOAD (E1.37-4): one packet of file data at its offset in the file, with the CRC of the packet.</summary>
[DataTreeObject(ERDM_Parameter.FTC_TRANSFER_UPLOAD, Command.ECommandDublicate.SetRequest)]
public class FtcTransferUploadSetRequest : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcTransferUploadSetRequest(
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("data_offset")] uint dataOffset,
        [DataTreeObjectParameter("data")] byte[] data,
        [DataTreeObjectParameter("packet_crc")] ushort packetCrc)
    {
        SessionId = sessionId;
        DataOffset = dataOffset;
        Data = data ?? Array.Empty<byte>();
        PacketCrc = packetCrc;
    }

    [DataTreeObjectProperty("session_id", 0)]
    public byte SessionId { get; private set; }
    [DataTreeObjectProperty("data_offset", 1)]
    public uint DataOffset { get; private set; }
    [DataTreeObjectProperty("data", 2)]
    public byte[] Data { get; private set; }
    [DataTreeObjectProperty("packet_crc", 3)]
    public ushort PacketCrc { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Tools.ValueToData(DataOffset));
        data.AddRange(Data);
        data.AddRange(Tools.ValueToData(PacketCrc));
        return data.ToArray();
    }
}
