using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>GET/SET:FTC_COMMIT (E1.37-4): asks whether the uploaded file is validated (GET) or makes the responder take it (SET). The flags repeat the TransferFlags of SET:FTC_INITIATE.</summary>
[DataTreeObject(ERDM_Parameter.FTC_COMMIT, Command.ECommandDublicate.GetRequest)]
[DataTreeObject(ERDM_Parameter.FTC_COMMIT, Command.ECommandDublicate.SetRequest)]
public class FtcCommitRequest : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcCommitRequest(
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("commit_flags/test_mode")] bool testMode,
        [DataTreeObjectParameter("commit_flags/download")] bool download)
    {
        SessionId = sessionId;
        TestMode = testMode;
        Download = download;
    }

    [DataTreeObjectProperty("session_id", 0)]
    public byte SessionId { get; private set; }
    [DataTreeObjectProperty("commit_flags/test_mode", 0)]
    public bool TestMode { get; private set; }
    [DataTreeObjectProperty("commit_flags/download", 1)]
    public bool Download { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Tools.ValueToData((ushort)((TestMode ? 1 : 0) | (Download ? 2 : 0))));
        return data.ToArray();
    }
}
