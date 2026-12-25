using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>GET:FTC_INITIATE (E1.37-4): asks for the transfer parameters of a file without starting a transfer. The SessionID is 0.</summary>
[DataTreeObject(ERDM_Parameter.FTC_INITIATE, Command.ECommandDublicate.GetRequest)]
public class FtcInitiateGetRequest : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcInitiateGetRequest(
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("file_id")] byte fileId,
        [DataTreeObjectParameter("ftc_version_major")] byte versionMajor,
        [DataTreeObjectParameter("ftc_version_minor")] byte versionMinor,
        [DataTreeObjectParameter("transfer_flags/test_mode")] bool testMode,
        [DataTreeObjectParameter("transfer_flags/download")] bool download)
    {
        SessionId = sessionId;
        FileId = fileId;
        VersionMajor = versionMajor;
        VersionMinor = versionMinor;
        TestMode = testMode;
        Download = download;
    }

    [DataTreeObjectProperty("session_id", 0)]
    public byte SessionId { get; private set; }
    [DataTreeObjectProperty("file_id", 1)]
    public byte FileId { get; private set; }
    [DataTreeObjectProperty("ftc_version_major", 2)]
    public byte VersionMajor { get; private set; }
    [DataTreeObjectProperty("ftc_version_minor", 3)]
    public byte VersionMinor { get; private set; }
    [DataTreeObjectProperty("transfer_flags/test_mode", 0)]
    public bool TestMode { get; private set; }
    [DataTreeObjectProperty("transfer_flags/download", 1)]
    public bool Download { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Tools.ValueToData(FileId));
        data.AddRange(Tools.ValueToData(VersionMajor));
        data.AddRange(Tools.ValueToData(VersionMinor));
        data.AddRange(Tools.ValueToData((ushort)((TestMode ? 1 : 0) | (Download ? 2 : 0))));
        return data.ToArray();
    }
}
