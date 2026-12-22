using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Reflection;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The responder side of File Transfer Control (E1.37-4) beyond <see cref="TestFileTransferModule"/>: every refusal a generated device
/// answers with the ResponseStatus and ResponseData of the standard (Section 12, Table B), downloads with and without PacketCRC, FileCRC
/// and download key, test mode, the commit, FTC_CANCEL and the failsafe of Section 8.5.
/// </summary>
public class TestFileTransferResponder
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B60, 0x0001);

    private const ERDM_FtcCapabilities FIRMWARE = ERDM_FtcCapabilities.ACCEPT_UPLOAD | ERDM_FtcCapabilities.PROCESS_FILECRC
        | ERDM_FtcCapabilities.PROCESS_PACKETCRC | ERDM_FtcCapabilities.TESTMODE_SUPPORTED;
    private const ERDM_FtcCapabilities LOG = ERDM_FtcCapabilities.ACCEPT_DOWNLOAD | ERDM_FtcCapabilities.GENERATE_FILECRC
        | ERDM_FtcCapabilities.GENERATE_PACKETCRC;

    private static readonly byte[] LOG_CONTENT = Enumerable.Range(0, 250).Select(i => (byte)(i * 3)).ToArray();
    private static readonly byte[] KEYED_CONTENT = Enumerable.Range(0, 40).Select(i => (byte)(255 - i)).ToArray();
    private static readonly byte[] KEY = new byte[] { 0x10, 0x20, 0x30, 0x40 };

    internal sealed record Responder(MockGeneratedDevice1 Device, FileTransferModule Module, UID Uid) : IDisposable
    {
        public void Dispose() => Device.Dispose();
    }

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>
    /// 1 firmware (upload, FileCRC, PacketCRC, test mode), 2 log (download, FileCRC, PacketCRC), 3 keyed (download with a key),
    /// 4 settings (upload, no test mode, its own validation), 5 dump (download, nothing to download), 6 broken (validation fails hard).
    /// </summary>
    internal static async Task<Responder> CreateResponder(ushort manufacturer, FtcTiming? timing = null)
    {
        var uid = new UID(manufacturer, 0x0001);
        var files = new[]
        {
            new FtcFile(1, FIRMWARE, "Firmware", "bin", 1024),
            new FtcFile(2, LOG, "Log", "txt", content: LOG_CONTENT),
            new FtcFile(3, ERDM_FtcCapabilities.ACCEPT_DOWNLOAD | ERDM_FtcCapabilities.DOWNLOAD_KEY, "Keyed", "dat", content: KEYED_CONTENT) { DownloadKey = KEY },
            new FtcFile(4, ERDM_FtcCapabilities.ACCEPT_UPLOAD, "Settings", "cfg") { Validate = data => data[0] == 0x01 },
            new FtcFile(5, ERDM_FtcCapabilities.ACCEPT_DOWNLOAD, "Dump", "bin"),
            new FtcFile(6, ERDM_FtcCapabilities.ACCEPT_UPLOAD, "Broken", "bin") { Validate = _ => throw new InvalidOperationException("the check of the simulated device failed") },
        };
        var device = new MockGeneratedDevice1(uid, new IModule[] { new FileTransferModule(files, timing ?? new FtcTiming { TransferBlockSize = 100, CommitTime = 1500 }) });
        await Wait.UntilAsync(() => device.IsInitialized);
        Assert.That(device.IsInitialized, Is.True);
        return new Responder(device, device.Modules.OfType<FileTransferModule>().Single(), uid);
    }

    [Test]
    public void TestConstructor_RefusesInvalidFilesAndTiming()
    {
        var file = new FtcFile(1, FIRMWARE, "Firmware", "bin");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => new FileTransferModule((IEnumerable<FtcFile>)null!), Throws.ArgumentNullException);
            Assert.That(() => new FileTransferModule(Array.Empty<FtcFile>()), Throws.ArgumentException);
            Assert.That(() => new FileTransferModule(new[] { file, new FtcFile(1, LOG, "Log", "txt") }), Throws.ArgumentException, "a FileID only once");
            Assert.That(() => new FileTransferModule(new[] { file }, new FtcTiming { TransferBlockSize = 0 }), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new FileTransferModule(new[] { file }, new FtcTiming { TransferBlockSize = 225 }), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new FtcFile(0, FIRMWARE, "x", "bin"), Throws.TypeOf<ArgumentOutOfRangeException>(), "0 is FTC_DEF_NO_FILEID_OFFERED");
            Assert.That(() => new FtcFile(0xFF, FIRMWARE, "x", "bin"), Throws.TypeOf<ArgumentOutOfRangeException>(), "0xFF is FTC_DEF_MULTIPLE_FILEID");
        }

        var module = new FileTransferModule(new[] { file });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.DisplayName, Is.EqualTo("File Transfer"));
            Assert.That(module.Files, Has.Count.EqualTo(1));
            Assert.That(module.FileList.Single().FileId, Is.EqualTo(1));
            Assert.That(module.Timing.TransferBlockSize, Is.EqualTo(224), "the largest block by default");
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.FTC_INITIATE, ERDM_Command.SET_COMMAND), Is.False, "no device yet");
            Assert.That(module.RemoteUID, Is.Null);
            Assert.That(module.State, Is.EqualTo(EFtcTransferState.Idle));
            Assert.That(FtcParameterSet.Standard.All, Has.Length.EqualTo(6));
        }
        Assert.That(async () => await module.UploadAsync(1, new byte[] { 1 }), Throws.InvalidOperationException, "a transfer is done by a remote device");
        Assert.That(async () => await module.DownloadAsync(1), Throws.InvalidOperationException);
        Assert.That(async () => await module.CancelAsync(), Throws.InvalidOperationException);
        Assert.That(async () => await module.GetTransferParametersAsync(), Throws.InvalidOperationException);
    }

    /// <summary>E1.37-4 13.1: GET:FTC_INITIATE with a SessionID or another major version.</summary>
    [Test]
    public async Task TestGetInitiate_Refusals()
    {
        using var r = await CreateResponder(0x7B61);
        // a SessionID in GET:FTC_INITIATE is outside the define: the parser would not build it, so the byte is set here
        var withSessionData = PayloadTestTools.GetRequestData(ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 1, 1, 0, false, false));
        withSessionData[0] = 0x33;
        var withSession = sendRaw<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, withSessionData);
        var otherVersion = send<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 1, 2, 0, false, false));
        var several = send<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 0, 1, 0, false, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withSession.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
            Assert.That(withSession.ResponseData, Is.EqualTo(0x00330000u), "received SessionID, expected none");
            Assert.That(otherVersion.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FTCVERSION_ERROR));
            Assert.That(otherVersion.ResponseData, Is.EqualTo(0x00010000u), "the version of the responder: 1.0");
            Assert.That(several.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(several.FileId, Is.EqualTo(AbstractFileTransferModule.MultipleFileIds));
            Assert.That(several.Capabilities, Is.EqualTo(r.Module.Files.Aggregate(ERDM_FtcCapabilities.NONE, (c, f) => c | f.Capabilities)), "all files together");
        }
    }

    /// <summary>E1.37-4 13.1: SET:FTC_INITIATE refusals with their ResponseData.</summary>
    [Test]
    public async Task TestSetInitiate_Refusals()
    {
        using var r = await CreateResponder(0x7B62);
        byte[] file = Enumerable.Range(0, 50).Select(i => (byte)i).ToArray();
        var good = initiate(0x41, 1, file);
        var badCrc = new FtcInitiateSetRequest(0x41, 1, 1, 0, false, false, (uint)file.Length, file.Take(16).ToArray(), FtcCrc.Calculate(file), (ushort)(good.PacketCrc ^ 0x0101));

        using (Assert.EnterMultipleScope())
        {
            var crc = setInitiate(r, badCrc);
            Assert.That(crc.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.PACKET_CRC_ERROR));
            Assert.That(crc.ResponseData, Is.EqualTo(((uint)badCrc.PacketCrc << 16) | good.PacketCrc), "received CRC, calculated CRC");

            Assert.That(setInitiate(r, initiate(0x41, 1, file, versionMajor: 0)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FTCVERSION_ERROR));

            var unsupported = setInitiate(r, initiate(0x41, 9, file));
            Assert.That(unsupported.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.UNSUPPORTED_FILEID));
            Assert.That(unsupported.ResponseData, Is.EqualTo(0x000900FFu), "offered FileID, supported FileID (several)");

            var choose = setInitiate(r, initiate(0x41, 0, file));
            Assert.That((choose.ResponseStatus, choose.FileId), Is.EqualTo((ERDM_FtcResponseStatus.STATUS_OK, AbstractFileTransferModule.MultipleFileIds)), "several files: the controller has to choose");

            Assert.That(setInitiate(r, initiate(0x41, 4, file, testMode: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.UNRESOLVED_ERROR), "no test mode for this file");
            Assert.That(setInitiate(r, initiate(0x41, 2, Array.Empty<byte>(), download: true, testMode: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.UNRESOLVED_ERROR), "test mode is for uploads");
            Assert.That(setInitiate(r, initiate(0x41, 1, Array.Empty<byte>(), download: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INVALID_DIRECTION));
            Assert.That(setInitiate(r, initiate(0x41, 3, new byte[] { 1, 2, 3, 4 }, download: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.DOWNLOAD_KEY_REQUIRED));
            Assert.That(setInitiate(r, initiate(0x41, 5, Array.Empty<byte>(), download: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILE_NOT_AVAILABLE));

            var tooLarge = setInitiate(r, initiate(0x41, 1, new byte[1025]));
            Assert.That(tooLarge.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILESIZE_ERROR));
            Assert.That(tooLarge.ResponseData, Is.EqualTo(1024u), "the largest file");
            Assert.That(setInitiate(r, initiate(0x41, 1, Array.Empty<byte>())).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILESIZE_ERROR), "an upload has data");

            Assert.That(send<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 1, 1, 0, false, false)).SessionId,
                Is.Zero, "no session was opened");
        }
    }

    /// <summary>E1.37-4 13.1: GET:FTC_INITIATE during a session names its SessionID, FileID and the offset to continue at.</summary>
    [Test]
    public async Task TestGetInitiate_DuringASession()
    {
        using var r = await CreateResponder(0x7B63);
        byte[] file = Enumerable.Range(0, 150).Select(i => (byte)i).ToArray();
        Assert.That(setInitiate(r, initiate(0x51, 1, file)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        Assert.That(upload(r, 0x51, 0, file[..100]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));

        var running = send<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 0, 1, 0, false, false));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(running.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(running.SessionId, Is.EqualTo(0x51));
            Assert.That(running.FileId, Is.EqualTo(1));
            Assert.That(running.FileSize, Is.EqualTo(150));
            Assert.That(running.DataOffset, Is.EqualTo(100), "where to continue");
        }

        Assert.That(setInitiate(r, initiate(0x52, 2, Array.Empty<byte>(), download: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_DL),
            "a new SET:FTC_INITIATE ends the open session");
        download(r, 0x52, ERDM_FtcDownloadCommand.GET_NEXT_PACKET);
        var downloading = send<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 0, 1, 0, false, true));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(downloading.SessionId, Is.EqualTo(0x52));
            Assert.That(downloading.FileSize, Is.EqualTo(LOG_CONTENT.Length));
            Assert.That(downloading.DataOffset, Is.Zero, "the offset of the last packet");
            Assert.That(downloading.TransferBlockSize, Is.EqualTo(100));
            Assert.That(downloading.AccumulatedByteCount, Is.Zero, "no accumulated byte delay for a download");
        }
        Assert.That(upload(r, 0x51, 100, file[100..]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH), "the upload session is gone");
    }

    /// <summary>E1.37-4 13.6: a download packet by packet, with PacketCRC, RESEND_LAST_PACKET and the FileCRC at the end.</summary>
    [Test]
    public async Task TestDownload_WithPacketCrcAndFileCrc()
    {
        using var r = await CreateResponder(0x7B64);
        Assert.That(download(r, 0x61, ERDM_FtcDownloadCommand.GET_NEXT_PACKET).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "no session");
        var initiated = setInitiate(r, initiate(0x61, 2, Array.Empty<byte>(), download: true));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(initiated.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_DL));
            Assert.That(initiated.FileSize, Is.EqualTo(LOG_CONTENT.Length));
            Assert.That(initiated.Capabilities, Is.EqualTo(LOG));
            Assert.That(download(r, 0x61, ERDM_FtcDownloadCommand.RESEND_LAST_PACKET).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "nothing sent yet");
            Assert.That(download(r, 0x61, ERDM_FtcDownloadCommand.GET_FILE_CRC).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "not complete yet");
            Assert.That(download(r, 0x62, ERDM_FtcDownloadCommand.GET_NEXT_PACKET).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
        }

        var received = new List<byte>();
        var first = download(r, 0x61, ERDM_FtcDownloadCommand.GET_NEXT_PACKET, out byte[] firstData);
        var again = download(r, 0x61, ERDM_FtcDownloadCommand.RESEND_LAST_PACKET, out byte[] againData);
        received.AddRange(first.Data);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(first.Data, Is.EqualTo(LOG_CONTENT[..100]));
            Assert.That(first.PacketCrc, Is.EqualTo(FtcCrc.CalculatePacketCrc(firstData)), "over the Parameter Data in front of it");
            Assert.That(again.Data, Is.EqualTo(first.Data), "the same packet again");
            Assert.That(againData, Is.EqualTo(firstData));
        }
        FtcTransferDownloadResponse last;
        do
        {
            last = download(r, 0x61, ERDM_FtcDownloadCommand.GET_NEXT_PACKET, out byte[] data);
            Assert.That(last.PacketCrc, Is.EqualTo(FtcCrc.CalculatePacketCrc(data)));
            received.AddRange(last.Data);
        }
        while (last.ResponseStatus == ERDM_FtcResponseStatus.STATUS_OK);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(last.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
            Assert.That(received, Is.EqualTo(LOG_CONTENT));
            Assert.That(download(r, 0x61, ERDM_FtcDownloadCommand.RESEND_LAST_PACKET).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE), "the last packet again");
            Assert.That(download(r, 0x61, ERDM_FtcDownloadCommand.GET_NEXT_PACKET).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "nothing more to send");
            var crc = download(r, 0x61, ERDM_FtcDownloadCommand.GET_FILE_CRC);
            Assert.That(crc.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC));
            Assert.That(crc.ResponseData, Is.EqualTo((uint)FtcCrc.Calculate(LOG_CONTENT)));
            Assert.That(commit(r, ERDM_Command.SET_COMMAND, 0x61).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INVALID_DIRECTION), "a download is not committed");
            Assert.That(upload(r, 0x61, 0, new byte[] { 1 }).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "no upload in a download session");
        }
    }

    /// <summary>E1.37-4 13.6: a file without GENERATE_PACKETCRC / GENERATE_FILECRC, with a download key.</summary>
    [Test]
    public async Task TestDownload_WithKey_WithoutCrcs()
    {
        using var r = await CreateResponder(0x7B65);
        var initiated = setInitiate(r, initiate(0x71, 3, KEY, download: true));
        Assert.That(initiated.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_DL), "the key (filled up to 16 bytes with 0)");
        var packet = download(r, 0x71, ERDM_FtcDownloadCommand.GET_NEXT_PACKET);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(packet.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
            Assert.That(packet.Data, Is.EqualTo(KEYED_CONTENT));
            Assert.That(packet.PacketCrc, Is.Zero, "no PacketCRC");
            Assert.That(download(r, 0x71, ERDM_FtcDownloadCommand.GET_FILE_CRC).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILE_CRC_NOT_SUPPORTED));
        }

        // command 9 is no FTC_TD command: the define would not build it, so the bytes are given here (SessionID, command, offset)
        var request = createRequest(r.Uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD);
        request.ParameterData = new byte[] { 0x71, 9, 0, 0, 0, 0 };
        var response = r.Device.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        var value = (FtcTransferDownloadResponse)response.Value;
        Assert.That((value.ResponseStatus, value.ResponseData), Is.EqualTo((ERDM_FtcResponseStatus.DOWNLOAD_COMMAND_ERROR, 9u)));
    }

    /// <summary>E1.37-4 13.2 / 13.3: the progress of an upload, the last packet again after the transfer, the commit in test mode.</summary>
    [Test]
    public async Task TestUpload_ProgressRepeatAndTestMode()
    {
        using var r = await CreateResponder(0x7B66);
        bool committed = false;
        r.Module.FileCommitted += (_, _) => committed = true;
        byte[] file = Enumerable.Range(0, 150).Select(i => (byte)(i + 1)).ToArray();

        Assert.That(uploadProgress(r, 0x31).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "no session");
        Assert.That(setInitiate(r, initiate(0x31, 1, file, testMode: true)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        Assert.That(commit(r, ERDM_Command.GET_COMMAND, 0x31, testMode: true).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "not complete yet");
        upload(r, 0x31, 0, file[..100]);
        var progress = uploadProgress(r, 0x31);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((progress.ResponseStatus, progress.DataOffset), Is.EqualTo((ERDM_FtcResponseStatus.STATUS_OK, 100u)));
            Assert.That(uploadProgress(r, 0x32).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
        }
        var lastPacket = FileTransferModule.uploadPacket(0x31, 100, file[100..]);
        Assert.That(send<FtcTransferUploadResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, lastPacket).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(send<FtcTransferUploadResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, lastPacket).ResponseStatus,
                Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE), "the last packet again (its response was lost)");
            Assert.That(upload(r, 0x31, 0, file[..100]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "the transfer is complete");
            var done = uploadProgress(r, 0x31);
            Assert.That((done.ResponseStatus, done.DataOffset), Is.EqualTo((ERDM_FtcResponseStatus.TRANSFER_COMPLETE, 150u)));

            Assert.That(commit(r, ERDM_Command.GET_COMMAND, 0x31, testMode: false).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "the flags differ from the initiate");
            Assert.That(commit(r, ERDM_Command.GET_COMMAND, 0x32, testMode: true).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
            // SessionID 0xFF is outside the define of FTC_COMMIT: the parser would not build it, so the byte is set here
            var allData = PayloadTestTools.GetRequestData(ERDM_Parameter.FTC_COMMIT, new FtcCommitRequest(0x31, true, false));
            allData[0] = AbstractFileTransferModule.SessionIdAll;
            var all = sendRaw<FtcCommitResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_COMMIT, allData);
            Assert.That((all.ResponseStatus, all.ResponseData), Is.EqualTo((ERDM_FtcResponseStatus.SESSIONID_MISMATCH, 0x00FF0031u)));
        }

        var test = commit(r, ERDM_Command.SET_COMMAND, 0x31, testMode: true);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(test.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(test.TestMode, Is.True);
            Assert.That(test.CalculatedFileCrc, Is.EqualTo(FtcCrc.Calculate(file)), "the FileCRC as normal");
            Assert.That(test.ResponseData, Is.EqualTo(1500u), "the commit time is reported as normal");
            Assert.That(test.ExpectedUid, Is.EqualTo(r.Uid), "the current UID");
            Assert.That(r.Module.Files[0].Content, Is.Null, "nothing kept in test mode");
            Assert.That(commit(r, ERDM_Command.SET_COMMAND, 0x31, testMode: true).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "back to idle");
        }
        await Task.Delay(100);
        Assert.That(committed, Is.False);
    }

    /// <summary>E1.37-4 9.3: the validation of the file fails (VALIDATION_ERROR); without PROCESS_FILECRC no FileCRC is reported.</summary>
    [Test]
    public async Task TestUpload_ValidationError()
    {
        using var r = await CreateResponder(0x7B67);
        byte[] invalid = new byte[] { 0x02, 0x03, 0x04 };
        Assert.That(setInitiate(r, initiate(0x21, 4, invalid)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        Assert.That(upload(r, 0x21, 0, invalid).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
        var validated = commit(r, ERDM_Command.GET_COMMAND, 0x21);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(validated.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.VALIDATION_ERROR));
            Assert.That(validated.CalculatedFileCrc, Is.Zero, "no PROCESS_FILECRC");
            Assert.That(commit(r, ERDM_Command.SET_COMMAND, 0x21).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.VALIDATION_ERROR));
            Assert.That(r.Module.Files[3].Content, Is.Null);
        }

        byte[] valid = new byte[] { 0x01, 0x03 };
        Assert.That(setInitiate(r, initiate(0x22, 4, valid)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        upload(r, 0x22, 0, valid);
        Assert.That(commit(r, ERDM_Command.SET_COMMAND, 0x22).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
        Assert.That(r.Module.Files[3].Content, Is.EqualTo(valid));

        Assert.That(setInitiate(r, initiate(0x23, 6, valid)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        upload(r, 0x23, 0, valid);
        Assert.That(commit(r, ERDM_Command.GET_COMMAND, 0x23).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.VALIDATION_ERROR), "a check that fails hard");
    }

    /// <summary>E1.37-4 13.4 / 12.1.7: FTC_CANCEL of every session, of no session and of another session.</summary>
    [Test]
    public async Task TestCancel()
    {
        using var r = await CreateResponder(0x7B68);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cancel(r, 0x11).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "before an initiate");
            Assert.That(cancel(r, AbstractFileTransferModule.SessionIdAll).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK), "every session: also none");
            Assert.That(commit(r, ERDM_Command.SET_COMMAND, 0x11).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "before an initiate");
        }
        Assert.That(setInitiate(r, initiate(0x11, 1, new byte[] { 1, 2, 3 })).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        var other = cancel(r, 0x12);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(other.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
            Assert.That(other.ResponseData, Is.EqualTo(0x00120011u), "received, expected");
            Assert.That(uploadProgress(r, 0x11).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK), "the session stays");
        }
        Assert.That(cancel(r, AbstractFileTransferModule.SessionIdAll).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
        Assert.That(uploadProgress(r, 0x11).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "cancelled");
    }

    /// <summary>E1.37-4 5.8: FTC is a matter of the root device; a command class the parameter does not have; Parameter Data the parser can not read.</summary>
    [Test]
    public async Task TestSubDeviceCommandClassAndFormat()
    {
        using var r = await CreateResponder(0x7B69);
        IParameterIDModule module = r.Module;

        var subDevice = createRequest(r.Uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new SubDevice(1));
        subDevice.ParameterData = PayloadTestTools.GetRequestData(ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 1, 1, 0, false, false));
        assertNack(module.HandleRequest(subDevice), ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE);

        var setDownload = createRequest(r.Uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD);
        setDownload.ParameterData = new byte[] { 1, 1, 0, 0, 0, 0 };
        assertNack(module.HandleRequest(setDownload), ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);
        var getCancel = createRequest(r.Uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_CANCEL);
        getCancel.ParameterData = new byte[] { 1 };
        assertNack(module.HandleRequest(getCancel), ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);

        Assert.That(module.IsHandlingParameter(ERDM_Parameter.FTC_FILELIST, ERDM_Command.GET_COMMAND), Is.False, "answered from its value");
        Assert.That(module.IsHandlingParameter(ERDM_Parameter.FTC_INITIATE, ERDM_Command.GET_COMMAND_RESPONSE), Is.False);

        // the module itself, without the check of the length the device does before: Parameter Data the parser can not read
        foreach (var (command, parameter) in new[] {
            (ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE), (ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE),
            (ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD), (ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD),
            (ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_COMMIT), (ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_CANCEL),
            (ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD) })
        {
            var request = createRequest(r.Uid, command, parameter);
            request.ParameterData = Array.Empty<byte>();
            assertNack(module.HandleRequest(request), ERDM_NackReason.FORMAT_ERROR);
        }
    }

    /// <summary>E1.37-4 8.5: a session without FTC messages for 10 minutes is cancelled.</summary>
    [Test]
    public async Task TestFailsafe_IdleSessionIsCancelled()
    {
        using var r = await CreateResponder(0x7B6A);
        byte[] file = new byte[] { 1, 2, 3, 4 };
        Assert.That(setInitiate(r, initiate(0x0A, 1, file)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));

        SetSessionLastActivity(r.Module, DateTime.UtcNow - TimeSpan.FromMinutes(9));
        Assert.That(uploadProgress(r, 0x0A).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK), "within 10 minutes");

        SetSessionLastActivity(r.Module, DateTime.UtcNow - AbstractFileTransferModule.FailsafeTime - TimeSpan.FromSeconds(1));
        Assert.That(upload(r, 0x0A, 0, file).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "the session was cancelled");
    }

    /// <summary>
    /// E1.37-4 8.5: the responder returns to normal operation after 10 minutes without FTC messages, also when no further request comes:
    /// the check of the failsafe drops the session by itself.
    /// </summary>
    [Test]
    public async Task TestFailsafe_SessionIsDroppedWithoutARequest()
    {
        using var r = await CreateResponder(0x7D10);
        byte[] file = new byte[] { 1, 2, 3, 4 };
        Assert.That(setInitiate(r, initiate(0x0C, 1, file)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        var sessionField = typeof(AbstractFileTransferModule).GetField("session", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var check = typeof(AbstractFileTransferModule).GetMethod("checkFailsafe", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.That(AbstractFileTransferModule.FailsafeCheckInterval, Is.LessThan(AbstractFileTransferModule.FailsafeTime));

        // what the timer of the module does every FailsafeCheckInterval
        SetSessionLastActivity(r.Module, DateTime.UtcNow - TimeSpan.FromMinutes(9));
        check.Invoke(r.Module, null);
        Assert.That(sessionField.GetValue(r.Module), Is.Not.Null, "within 10 minutes");

        SetSessionLastActivity(r.Module, DateTime.UtcNow - AbstractFileTransferModule.FailsafeTime - TimeSpan.FromSeconds(1));
        check.Invoke(r.Module, null);
        Assert.That(sessionField.GetValue(r.Module), Is.Null, "dropped without a request");
    }

    /// <summary>Sets the time of the last FTC message of the open session of a generated device: the 10 minutes of the failsafe are not waited for.</summary>
    internal static void SetSessionLastActivity(AbstractFileTransferModule module, DateTime time)
    {
        var session = typeof(AbstractFileTransferModule).GetField("session", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(module);
        Assert.That(session, Is.Not.Null, "a session is open");
        session!.GetType().GetField("LastActivity", BindingFlags.Instance | BindingFlags.Public)!.SetValue(session, time);
    }

    internal static FtcInitiateSetRequest initiate(byte session, byte fileId, byte[] file, bool download = false, bool testMode = false, byte versionMajor = 1)
        => FileTransferModule.initiatePacket(session, fileId, versionMajor, 0, testMode, download, (uint)(download ? 0 : file.Length),
            file.Concat(new byte[16]).Take(16).ToArray(), download ? (ushort)0 : FtcCrc.Calculate(file));
    internal static FtcInitiateResponse setInitiate(Responder r, FtcInitiateSetRequest request)
        => send<FtcInitiateResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE, request);
    internal static FtcTransferUploadResponse upload(Responder r, byte session, uint offset, byte[] data)
        => send<FtcTransferUploadResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, FileTransferModule.uploadPacket(session, offset, data));
    internal static FtcTransferUploadResponse uploadProgress(Responder r, byte session)
        => send<FtcTransferUploadResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, session);
    private static FtcCommitResponse commit(Responder r, ERDM_Command command, byte session, bool testMode = false)
        => send<FtcCommitResponse>(r, command, ERDM_Parameter.FTC_COMMIT, new FtcCommitRequest(session, testMode, false));
    private static FtcStatusResponse cancel(Responder r, byte session)
        => send<FtcStatusResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_CANCEL, session);
    private static FtcTransferDownloadResponse download(Responder r, byte session, ERDM_FtcDownloadCommand command)
        => download(r, session, command, out _);
    private static FtcTransferDownloadResponse download(Responder r, byte session, ERDM_FtcDownloadCommand command, out byte[] parameterData)
        => send<FtcTransferDownloadResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD, new FtcTransferDownloadRequest(session, (byte)command, 0), out parameterData);

    internal static T send<T>(Responder r, ERDM_Command command, ERDM_Parameter parameter, object payload) where T : class
        => send<T>(r, command, parameter, payload, out _);
    internal static byte[] withSessionId(byte[] file, byte sessionId)
    {
        byte[] data = PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_INITIATE, initiate(0x41, 1, file));
        data[0] = sessionId;
        ushort crc = FtcCrc.CalculatePacketCrc(data);
        data[^2] = (byte)(crc >> 8);
        data[^1] = (byte)crc;
        return data;
    }
    internal static T sendRaw<T>(Responder r, ERDM_Command command, ERDM_Parameter parameter, byte[] data) where T : class
    {
        var request = createRequest(r.Uid, command, parameter);
        request.ParameterData = data;
        var response = r.Device.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), $"{parameter} {command}: {response}");
        Assert.That(response.Value, Is.InstanceOf<T>(), $"{parameter} {command}: {response}");
        return (T)response.Value;
    }
    /// <summary>A request to the generated device: an FTC request is answered with ACK and a ResponseStatus (Section 12).</summary>
    private static T send<T>(Responder r, ERDM_Command command, ERDM_Parameter parameter, object payload, out byte[] parameterData) where T : class
    {
        var request = createRequest(r.Uid, command, parameter);
        request.ParameterData = command == ERDM_Command.GET_COMMAND
            ? PayloadTestTools.GetRequestData(parameter, payload)
            : PayloadTestTools.SetRequestData(parameter, payload);
        var response = r.Device.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), $"{parameter} {command}: {response}");
        Assert.That(response.Value, Is.InstanceOf<T>(), $"{parameter} {command}: {response}");
        parameterData = response.ParameterData;
        return (T)response.Value;
    }
    private static RDMMessage createRequest(UID uid, ERDM_Command command, ERDM_Parameter parameter, SubDevice? subDevice = null)
    {
        return new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = subDevice ?? SubDevice.Root,
        };
    }
    private static void assertNack(RDMMessage? response, ERDM_NackReason reason)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(reason));
        }
    }
}
