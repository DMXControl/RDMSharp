using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>The response to GET/SET:FTC_COMMIT (E1.37-4): with STATUS_OK the ResponseData is the commit time in ms; the UID the device answers with afterwards (0 if unknown).</summary>
[DataTreeObject(ERDM_Parameter.FTC_COMMIT, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.FTC_COMMIT, Command.ECommandDublicate.SetResponse)]
public class FtcCommitResponse : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcCommitResponse(
        [DataTreeObjectParameter("response_status")] byte responseStatus,
        [DataTreeObjectParameter("response_data")] uint responseData,
        [DataTreeObjectParameter("commit_flags/test_mode")] bool testMode,
        [DataTreeObjectParameter("commit_flags/download")] bool download,
        [DataTreeObjectParameter("calculated_file_crc")] ushort calculatedFileCrc,
        [DataTreeObjectParameter("expected_uid")] UID expectedUid)
    {
        ResponseStatus = (ERDM_FtcResponseStatus)responseStatus;
        ResponseData = responseData;
        TestMode = testMode;
        Download = download;
        CalculatedFileCrc = calculatedFileCrc;
        ExpectedUid = expectedUid;
    }

    [DataTreeObjectProperty("response_status", 0)]
    public ERDM_FtcResponseStatus ResponseStatus { get; private set; }
    [DataTreeObjectProperty("response_data", 1)]
    public uint ResponseData { get; private set; }
    [DataTreeObjectProperty("commit_flags/test_mode", 0)]
    public bool TestMode { get; private set; }
    [DataTreeObjectProperty("commit_flags/download", 1)]
    public bool Download { get; private set; }
    [DataTreeObjectProperty("calculated_file_crc", 3)]
    public ushort CalculatedFileCrc { get; private set; }
    [DataTreeObjectProperty("expected_uid", 4)]
    public UID ExpectedUid { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData((byte)ResponseStatus));
        data.AddRange(Tools.ValueToData(ResponseData));
        data.AddRange(Tools.ValueToData((ushort)((TestMode ? 1 : 0) | (Download ? 2 : 0))));
        data.AddRange(Tools.ValueToData(CalculatedFileCrc));
        data.AddRange(Tools.ValueToData(ExpectedUid));
        return data.ToArray();
    }
}
