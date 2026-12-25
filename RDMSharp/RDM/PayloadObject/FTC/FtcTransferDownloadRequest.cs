using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>GET:FTC_TRANSFER_DOWNLOAD (E1.37-4): asks for the next packet, the last packet again or the FileCRC. The offset is used by manufacturer specific commands only.</summary>
[DataTreeObject(ERDM_Parameter.FTC_TRANSFER_DOWNLOAD, Command.ECommandDublicate.GetRequest)]
public class FtcTransferDownloadRequest : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcTransferDownloadRequest(
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("command")] byte downloadCommand,
        [DataTreeObjectParameter("data_offset")] uint dataOffset)
    {
        SessionId = sessionId;
        DownloadCommand = (ERDM_FtcDownloadCommand)downloadCommand;
        DataOffset = dataOffset;
    }

    [DataTreeObjectProperty("session_id", 0)]
    public byte SessionId { get; private set; }
    [DataTreeObjectProperty("command", 1)]
    public ERDM_FtcDownloadCommand DownloadCommand { get; private set; }
    [DataTreeObjectProperty("data_offset", 2)]
    public uint DataOffset { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Tools.ValueToData((byte)DownloadCommand));
        data.AddRange(Tools.ValueToData(DataOffset));
        return data.ToArray();
    }
}
