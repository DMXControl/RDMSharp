using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// File Transfer Control of E1.37-4 (<see cref="FileTransferModule"/>):
/// - the CRC and the SET:FTC_INITIATE of the example of the standard (Appendix D),
/// - a generated device takes an upload packet by packet, validates and commits it, and answers a wrong session, offset or CRC with the
///   ResponseStatus of the standard (never a NACK),
/// - a remote device uploads (also in test mode) and downloads.
/// </summary>
public class TestFileTransferModule
{
    private FtcMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.FTC_INITIATE, 333);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.FTC_INITIATE, 555);

    private const ERDM_FtcCapabilities FIRMWARE_CAPABILITIES = ERDM_FtcCapabilities.ACCEPT_UPLOAD | ERDM_FtcCapabilities.PROCESS_FILECRC
        | ERDM_FtcCapabilities.PROCESS_PACKETCRC | ERDM_FtcCapabilities.TESTMODE_SUPPORTED | ERDM_FtcCapabilities.FAIL_MAY_BRICK;
    private const ERDM_FtcCapabilities LOG_CAPABILITIES = ERDM_FtcCapabilities.ACCEPT_DOWNLOAD | ERDM_FtcCapabilities.GENERATE_FILECRC
        | ERDM_FtcCapabilities.GENERATE_PACKETCRC;

    /// <summary>The file of the example of Appendix D.</summary>
    private static readonly byte[] EXAMPLE_FILE = Convert.FromHexString("ECEF7BF000000003046ED8CF05F0E0CF");

    private static readonly byte[] LOG = Enumerable.Range(0, 1000).Select(i => (byte)(i * 7)).ToArray();

    private static FtcFile firmware() => new FtcFile(1, FIRMWARE_CAPABILITIES, "Firmware", "bin", 64 * 1024)
    {
        // a firmware of this device starts with 0xEC
        IsCompatible = (first, size) => first[0] == 0xEC,
    };
    private static FtcFile log() => new FtcFile(2, LOG_CAPABILITIES, "Log", "txt", content: LOG);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new FtcMockDevice(DEVCIE_UID, new FileTransferModule(new[] { firmware(), log() }, new FtcTiming { TransferBlockSize = 100, CommitTime = 50 }));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private FileTransferModule ftc => generated!.Modules.OfType<FileTransferModule>().Single();

    [Test]
    public void TestCrc_TheExampleOfTheStandard()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(FtcCrc.Calculate(EXAMPLE_FILE), Is.EqualTo(0xB3DD));
            // the Parameter Data of the example: SessionID 0x7D, FileID 1, version 1.00, no flags, 16 bytes
            var initiate = new FtcInitiateSetRequest(0x7D, 1, 1, 0, false, false, 16, EXAMPLE_FILE, 0xB3DD, 0);
            byte[] data = PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_INITIATE, initiate);
            Assert.That(data, Has.Length.EqualTo(30));
            Assert.That(FtcCrc.CalculatePacketCrc(data), Is.EqualTo(0xCAB0));
            Assert.That(Convert.ToHexString(data[..28]), Is.EqualTo("7D01010000000000001" + "0ECEF7BF000000003046ED8CF05F0E0CFB3DD"));
        }
    }

    [Test]
    public void TestParse_DataBeforeThePacketCrc()
    {
        var packet = FileTransferModule.uploadPacket(5, 200, new byte[] { 1, 2, 3, 4, 5 });
        byte[] data = PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_TRANSFER_UPLOAD, packet);
        Assert.That(data, Has.Length.EqualTo(7 + 5));
        var request = createRequest(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD);
        request.ParameterData = data;
        var parsed = request.Value as FtcTransferUploadSetRequest;
        Assert.That(parsed, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(parsed!.DataOffset, Is.EqualTo(200));
            Assert.That(parsed.Data, Is.EqualTo(new byte[] { 1, 2, 3, 4, 5 }));
            Assert.That(parsed.PacketCrc, Is.EqualTo(FtcCrc.CalculatePacketCrc(data)));
        }
    }

    [Test]
    public void TestParse_FlagsAtTheEnd_BigEndian()
    {
        // CommitFlags are the last field: test mode is the lowest bit of the 16 bit field
        byte[] data = PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_COMMIT, new FtcCommitRequest(9, true, false));
        Assert.That(data, Is.EqualTo(new byte[] { 9, 0x00, 0x01 }));
    }

    [Test]
    public void TestGetInitiate()
    {
        var response = initiateGet(1, false);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(response.SessionId, Is.Zero, "no session");
            Assert.That(response.FileId, Is.EqualTo(1));
            Assert.That(response.Capabilities, Is.EqualTo(FIRMWARE_CAPABILITIES));
            Assert.That(response.FileSize, Is.EqualTo(64 * 1024), "the largest upload");
            Assert.That(response.TransferBlockSize, Is.EqualTo(100));
            Assert.That(initiateGet(0, false).FileId, Is.EqualTo(FileTransferModule.MultipleFileIds), "two files: the controller has to choose");
            Assert.That(initiateGet(7, false).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.UNSUPPORTED_FILEID));
            Assert.That(initiateGet(2, true).FileSize, Is.EqualTo(LOG.Length), "the file of a download");
        }
    }

    [Test]
    public void TestFileList()
    {
        var response = get(ERDM_Parameter.FTC_FILELIST);
        var files = response.Value as FtcFileListEntry[];
        Assert.That(files, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(files!.Select(f => f.FileId), Is.EqualTo(new byte[] { 1, 2 }));
            Assert.That(files[0].Description, Is.EqualTo("Firmware"));
            Assert.That(files[0].Suffix, Is.EqualTo("bin"));
            Assert.That(files[1].Capabilities, Is.EqualTo(LOG_CAPABILITIES));
        }
    }

    [Test]
    public void TestUpload_PacketByPacket()
    {
        byte[] file = firmwareFile(250);
        bool committed = false;
        ftc.FileCommitted += (s, e) => committed = true;
        Assert.That(initiateSet(0x42, 1, file).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));

        var r1 = upload(0x42, 0, file[..100]);
        var r2 = upload(0x42, 100, file[100..200]);
        var r3 = upload(0x42, 200, file[200..]);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((r1.ResponseStatus, r1.DataOffset), Is.EqualTo((ERDM_FtcResponseStatus.STATUS_OK, 100u)));
            Assert.That((r2.ResponseStatus, r2.DataOffset), Is.EqualTo((ERDM_FtcResponseStatus.STATUS_OK, 200u)));
            Assert.That((r3.ResponseStatus, r3.DataOffset), Is.EqualTo((ERDM_FtcResponseStatus.TRANSFER_COMPLETE, 250u)));
        }

        var validated = commit(ERDM_Command.GET_COMMAND, 0x42);
        Assert.That(validated.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
        Assert.That(validated.CalculatedFileCrc, Is.EqualTo(FtcCrc.Calculate(file)));
        var done = commit(ERDM_Command.SET_COMMAND, 0x42);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(done.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(done.ResponseData, Is.EqualTo(50), "the commit time");
            Assert.That(done.ExpectedUid, Is.EqualTo(DEVCIE_UID));
            Assert.That(ftc.Files[0].Content, Is.EqualTo(file));
            Assert.That(initiateGet(1, false).SessionId, Is.Zero, "the session is over");
        }
        Assert.That(() => committed, Is.True.After(2000, 10));
    }

    [Test]
    public void TestUpload_Errors()
    {
        byte[] file = firmwareFile(150);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(upload(0x42, 0, file[..100]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "no session");
            Assert.That(initiateSet(0x42, 2, file).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INVALID_DIRECTION), "the log is a download");
            Assert.That(initiateSet(0x42, 1, new byte[] { 0x00, 1, 2 }).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILE_NOT_COMPATIBLE));
            Assert.That(initiateSet(0x42, 1, new byte[70 * 1024]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILESIZE_ERROR));
            Assert.That(initiateSet(0x42, 1, file).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));

            var mismatch = upload(0x43, 0, file[..100]);
            Assert.That(mismatch.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
            Assert.That(mismatch.ResponseData, Is.EqualTo(0x00430042u), "received, expected");

            var offset = upload(0x42, 100, file[100..]);
            Assert.That((offset.ResponseStatus, offset.ResponseData), Is.EqualTo((ERDM_FtcResponseStatus.OFFSET_ERROR, 0u)), "the expected offset");

            var badCrc = FileTransferModule.uploadPacket(0x42, 0, file[..100]);
            badCrc = new FtcTransferUploadSetRequest(0x42, 0, file[..100], (ushort)(badCrc.PacketCrc ^ 1));
            Assert.That(send<FtcTransferUploadResponse>(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, badCrc).ResponseStatus,
                Is.EqualTo(ERDM_FtcResponseStatus.PACKET_CRC_ERROR));

            Assert.That(upload(0x42, 0, file[..100]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(upload(0x42, 0, file[..100]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK), "the same packet again (its response was lost)");
            Assert.That(commit(ERDM_Command.SET_COMMAND, 0x42).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "data is missing");
            Assert.That(upload(0x42, 100, new byte[60]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILESIZE_ERROR), "more than declared");

            var cancel = send<FtcStatusResponse>(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_CANCEL, (byte)0x42);
            Assert.That(cancel.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(upload(0x42, 100, file[100..]).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.MODAL_ERROR), "cancelled");
        }
    }

    [Test]
    public void TestUpload_WrongFileCrc()
    {
        byte[] file = firmwareFile(50);
        var request = initiateRequest(0x42, 1, file, fileCrc: (ushort)(FtcCrc.Calculate(file) ^ 0xFFFF));
        Assert.That(send<FtcInitiateResponse>(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE, request).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
        Assert.That(upload(0x42, 0, file).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
        var response = commit(ERDM_Command.SET_COMMAND, 0x42);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FILE_CRC_ERROR));
            Assert.That(response.ResponseData & 0xFFFF, Is.EqualTo(FtcCrc.Calculate(file)), "the calculated FileCRC");
            Assert.That(ftc.Files[0].Content, Is.Null, "nothing taken");
        }
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice_UploadAndDownload()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);
        var module = mockDevice.Modules.OfType<FileTransferModule>().Single();
        await Wait.UntilAsync(() => module.FileList.Count == 2);
        await Wait.UntilAsync(() => mockDevice.AllDataPulled);
        // the steps of a transfer are no values: not read by themselves (GET:FTC_TRANSFER_UPLOAD would be read for each SessionID)
        Assert.That(mockDevice.GetAllParameterValues().Keys, Has.None.AnyOf(ERDM_Parameter.FTC_INITIATE, ERDM_Parameter.FTC_TRANSFER_UPLOAD,
            ERDM_Parameter.FTC_COMMIT, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD));

        byte[] file = firmwareFile(1234);
        var test = await module.UploadAsync(1, file, testMode: true);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(test.Success, Is.True, test.Message);
            Assert.That(test.FileCrc, Is.EqualTo(FtcCrc.Calculate(file)));
            Assert.That(ftc.Files[0].Content, Is.Null, "a test keeps nothing");
        }

        var progress = new List<long>();
        module.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(FileTransferModule.BytesTransferred))
                progress.Add(module.BytesTransferred);
        };
        var result = await module.UploadAsync(1, file);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.State, Is.EqualTo(EFtcTransferState.Completed));
            Assert.That(result.ExpectedUid, Is.EqualTo(DEVCIE_UID));
            Assert.That(ftc.Files[0].Content, Is.EqualTo(file));
            Assert.That(progress, Is.Ordered.And.Contains(1234L));
            Assert.That(module.State, Is.EqualTo(EFtcTransferState.Completed));
        }

        var download = await module.DownloadAsync(2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(download.Success, Is.True, download.Message);
            Assert.That(download.Data, Is.EqualTo(LOG));
            Assert.That(download.FileCrc, Is.EqualTo(FtcCrc.Calculate(LOG)));
        }

        var refused = await module.UploadAsync(1, new byte[] { 0x00, 1, 2 });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused.Success, Is.False);
            Assert.That(refused.Status, Is.EqualTo(ERDM_FtcResponseStatus.FILE_NOT_COMPATIBLE));
            Assert.That(module.State, Is.EqualTo(EFtcTransferState.Failed));
        }
    }

    /// <summary>
    /// A responder built on a draft of the standard (version 0.3): it answers the requests of version 1.0 with FTCVERSION_ERROR and its version,
    /// the controller asks again with that version and keeps it for the following transfers.
    /// </summary>
    [Test, Retry(3)]
    public async Task TestRemoteDevice_ResponderOfAnotherVersion()
    {
        generated!.Dispose();
        generated = new FtcMockDevice(DEVCIE_UID, new FileTransferModule(new[] { firmware(), log() }, new FtcTiming { TransferBlockSize = 100, CommitTime = 50 })
        {
            ResponderVersionMajor = 0,
            ResponderVersionMinor = 3,
        });
        while (!generated.IsInitialized)
            await Task.Delay(100);

        var refused = initiateGet(1, false);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.FTCVERSION_ERROR));
            Assert.That(refused.ResponseData, Is.EqualTo(0x00000003u), "major << 16 | minor");
        }

        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);
        var module = mockDevice.Modules.OfType<FileTransferModule>().Single();
        await Wait.UntilAsync(() => module.FileList.Count == 2);
        Assert.That(module.RequestVersion, Is.EqualTo("1.0"));

        var check = await module.GetTransferParametersAsync(1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(check.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(check.VersionMajor, Is.EqualTo(0));
            Assert.That(check.VersionMinor, Is.EqualTo(3));
            Assert.That(module.RequestVersion, Is.EqualTo("0.3"));
        }

        byte[] file = firmwareFile(345);
        var upload = await module.UploadAsync(1, file);
        Assert.That(upload.Success, Is.True, upload.Message);
        Assert.That(ftc.Files[0].Content, Is.EqualTo(file));

        var download = await module.DownloadAsync(2);
        Assert.That(download.Success, Is.True, download.Message);
        Assert.That(download.Data, Is.EqualTo(LOG));
    }

    /// <summary>The first request of a transfer is SET:FTC_INITIATE (no GET before): the version is learned there as well.</summary>
    [Test, Retry(3)]
    public async Task TestRemoteDevice_ResponderOfAnotherVersion_UploadFirst()
    {
        generated!.Dispose();
        generated = new FtcMockDevice(DEVCIE_UID, new FileTransferModule(new[] { firmware(), log() }, new FtcTiming { TransferBlockSize = 100, CommitTime = 50 })
        {
            ResponderVersionMajor = 0,
            ResponderVersionMinor = 3,
        });
        while (!generated.IsInitialized)
            await Task.Delay(100);

        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);
        var module = mockDevice.Modules.OfType<FileTransferModule>().Single();
        await Wait.UntilAsync(() => module.FileList.Count == 2);

        byte[] file = firmwareFile(250);
        var upload = await module.UploadAsync(1, file);
        Assert.That(upload.Success, Is.True, upload.Message);
        Assert.That(module.RequestVersion, Is.EqualTo("0.3"));
        Assert.That(ftc.Files[0].Content, Is.EqualTo(file));
    }

    /// <summary>Manufacturer specific parameters with the Parameter Data of FTC (a manufacturer that used them before the standard).</summary>
    private static readonly FtcParameterSet MANUFACTURER_PARAMETERS = new FtcParameterSet(
        (ERDM_Parameter)0x8F00, (ERDM_Parameter)0x8F01, (ERDM_Parameter)0x8F05, (ERDM_Parameter)0x8F02, (ERDM_Parameter)0x8F03, (ERDM_Parameter)0x8F04);

    private sealed class ManufacturerFileTransferModule : AbstractFileTransferModule
    {
        public ManufacturerFileTransferModule(IEnumerable<FtcFile> files, FtcTiming timing) : base(MANUFACTURER_PARAMETERS, "ManufacturerFileTransfer", files, timing)
        {
        }
        public ManufacturerFileTransferModule(AbstractRemoteRDMDevice device) : base(MANUFACTURER_PARAMETERS, device, "ManufacturerFileTransfer")
        {
        }
    }

    /// <summary>
    /// A module on manufacturer parameters registered with the Parameter Data of the FTC parameters: its file list is read, an upload and a
    /// download work, the transfer steps are not read as values.
    /// </summary>
    [Test, Retry(3)]
    public async Task TestRemoteDevice_ManufacturerParameters()
    {
        // a manufacturer of its own: the device model (supported parameters) is kept per manufacturer and model
        var uid = new UID((ushort)(DEVCIE_UID.ManufacturerID + 1), 556);
        var manufacturer = (EManufacturer)uid.ManufacturerID;
        var standard = FtcParameterSet.Standard;
        foreach (var (own, of) in MANUFACTURER_PARAMETERS.All.Zip(standard.All))
            MetadataFactory.RegisterPayloadOfStandardParameter(manufacturer, own, of);
        Assert.That(MetadataFactory.GetDefine(new ParameterBag((ERDM_Parameter)0x8F04, uid.ManufacturerID))?.PID, Is.EqualTo((ushort)ERDM_Parameter.FTC_FILELIST));

        generated!.Dispose();
        generated = new FtcMockDevice(uid, new ManufacturerFileTransferModule(new[] { firmware(), log() }, new FtcTiming { TransferBlockSize = 100, CommitTime = 50 }));
        while (!generated.IsInitialized)
            await Task.Delay(100);
        var responder = generated.Modules.OfType<ManufacturerFileTransferModule>().Single();

        using MockDevice mockDevice = new MockDevice(uid);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);
        Assert.That(mockDevice.Modules.OfType<FileTransferModule>(), Is.Empty, "no FTC parameters of the standard");
        var module = new ManufacturerFileTransferModule(mockDevice);
        module.ApplyCachedValues();
        await Wait.UntilAsync(() => module.FileList.Count == 2);
        await Wait.UntilAsync(() => mockDevice.AllDataPulled);
        Assert.That(mockDevice.GetAllParameterValues().Keys, Has.None.AnyOf((ERDM_Parameter)0x8F00, (ERDM_Parameter)0x8F01, (ERDM_Parameter)0x8F02, (ERDM_Parameter)0x8F05));

        byte[] file = firmwareFile(456);
        var upload = await module.UploadAsync(1, file);
        Assert.That(upload.Success, Is.True, upload.Message);
        Assert.That(responder.Files[0].Content, Is.EqualTo(file));

        var download = await module.DownloadAsync(2);
        Assert.That(download.Success, Is.True, download.Message);
        Assert.That(download.Data, Is.EqualTo(LOG));
    }

    private static byte[] firmwareFile(int length) => Enumerable.Range(0, length).Select(i => i == 0 ? (byte)0xEC : (byte)(i * 13)).ToArray();

    private static FtcInitiateSetRequest initiateRequest(byte session, byte fileId, byte[] file, bool download = false, ushort? fileCrc = null)
    {
        var request = new FtcInitiateSetRequest(session, fileId, 1, 0, false, download, (uint)file.Length, file.Take(16).ToArray(), fileCrc ?? FtcCrc.Calculate(file), 0);
        ushort crc = FtcCrc.CalculatePacketCrc(PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_INITIATE, request));
        return new FtcInitiateSetRequest(session, fileId, 1, 0, false, download, (uint)file.Length, file.Take(16).ToArray(), fileCrc ?? FtcCrc.Calculate(file), crc);
    }
    private FtcInitiateResponse initiateSet(byte session, byte fileId, byte[] file)
        => send<FtcInitiateResponse>(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE, initiateRequest(session, fileId, file));
    private FtcInitiateResponse initiateGet(byte fileId, bool download)
        => send<FtcInitiateResponse>(ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, fileId, 1, 0, false, download));
    private FtcTransferUploadResponse upload(byte session, uint offset, byte[] data)
        => send<FtcTransferUploadResponse>(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, FileTransferModule.uploadPacket(session, offset, data));
    private FtcCommitResponse commit(ERDM_Command command, byte session)
        => send<FtcCommitResponse>(command, ERDM_Parameter.FTC_COMMIT, new FtcCommitRequest(session, false, false));

    /// <summary>A request to the generated device: an FTC request is always answered with ACK and a ResponseStatus.</summary>
    private T send<T>(ERDM_Command command, ERDM_Parameter parameter, object payload) where T : class
    {
        var request = createRequest(command, parameter);
        request.ParameterData = command == ERDM_Command.GET_COMMAND
            ? PayloadTestTools.GetRequestData(parameter, payload)
            : PayloadTestTools.SetRequestData(parameter, payload);
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), $"{parameter} {command}: {response}");
        Assert.That(response.Value, Is.InstanceOf<T>(), $"{parameter} {command}: {response}");
        return (T)response.Value;
    }
    private RDMMessage get(ERDM_Parameter parameter)
        => generated!.ProcessRequestMessage_Internal(createRequest(ERDM_Command.GET_COMMAND, parameter));
    private static RDMMessage createRequest(ERDM_Command command, ERDM_Parameter parameter)
    {
        return new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
        };
    }

    class FtcMockDevice : MockGeneratedDevice1
    {
        public FtcMockDevice(UID uid, AbstractFileTransferModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
