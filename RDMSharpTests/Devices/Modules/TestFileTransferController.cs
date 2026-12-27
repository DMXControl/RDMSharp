using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The controller side of File Transfer Control (E1.37-4, <see cref="FileTransferModule.UploadAsync"/> / <see cref="FileTransferModule.DownloadAsync"/>)
/// against a responder that answers like a real device may: it switches to its bootloader, asks for time (STATUS_IN_PROGRESS), reports CRC
/// and offset errors, refuses, does not answer, or sends a broken packet. The controller keeps the delays, repeats a packet (3 times at
/// most), continues where the responder expects, cancels the session when the transfer fails or is cancelled, and checks the FileCRC.
/// </summary>
public class TestFileTransferController
{
    private static readonly byte[] KEY = new byte[] { 0x10, 0x20, 0x30, 0x40 };
    private static readonly byte[] LOG_CONTENT = Enumerable.Range(0, 250).Select(i => (byte)(i * 3)).ToArray();
    private static readonly byte[] KEYED_CONTENT = Enumerable.Range(0, 40).Select(i => (byte)(255 - i)).ToArray();

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>A responder with the parameters of the standard whose answers a test can replace or change.</summary>
    private sealed class ScriptedFileTransferModule : AbstractFileTransferModule
    {
        /// <summary>(request, the answer of the module) the answer to send; <c>null</c>: the answer of the module.</summary>
        public Func<RDMMessage, Func<RDMMessage>, RDMMessage?>? Script { get; set; }
        public int Initiates;

        public ScriptedFileTransferModule(IEnumerable<FtcFile> files, FtcTiming timing) : base(FtcParameterSet.Standard, "FileTransfer", files, timing)
        {
        }

        protected override RDMMessage handleRequest(RDMMessage message)
        {
            if (message.Parameter == ERDM_Parameter.FTC_INITIATE && message.Command == ERDM_Command.SET_COMMAND)
                Interlocked.Increment(ref Initiates);
            var script = Script;
            return script?.Invoke(message, () => base.handleRequest(message)) ?? base.handleRequest(message);
        }
    }

    private sealed class Setup : IDisposable
    {
        public required MockGeneratedDevice1 Generated;
        public required ScriptedFileTransferModule Responder;
        public required MockDevice Remote;
        public required FileTransferModule Module;
        public required UID Uid;
        public void Dispose()
        {
            Remote.Dispose();
            Generated.Dispose();
        }
    }

    /// <summary>1 firmware (upload, FileCRC, PacketCRC, test mode), 2 log (download, FileCRC, PacketCRC), 3 keyed (download with a key, no CRCs), 4 settings (its own validation).</summary>
    private static async Task<Setup> create(ushort manufacturer, FtcTiming? timing = null)
    {
        var uid = new UID(manufacturer, 0x0001);
        var files = new[]
        {
            new FtcFile(1, ERDM_FtcCapabilities.ACCEPT_UPLOAD | ERDM_FtcCapabilities.PROCESS_FILECRC | ERDM_FtcCapabilities.PROCESS_PACKETCRC
                | ERDM_FtcCapabilities.TESTMODE_SUPPORTED | ERDM_FtcCapabilities.BOOTLOADER_SWITCH, "Firmware", "bin", 4096),
            new FtcFile(2, ERDM_FtcCapabilities.ACCEPT_DOWNLOAD | ERDM_FtcCapabilities.GENERATE_FILECRC | ERDM_FtcCapabilities.GENERATE_PACKETCRC, "Log", "txt", content: LOG_CONTENT),
            new FtcFile(3, ERDM_FtcCapabilities.ACCEPT_DOWNLOAD | ERDM_FtcCapabilities.DOWNLOAD_KEY, "Keyed", "dat", content: KEYED_CONTENT) { DownloadKey = KEY },
            new FtcFile(4, ERDM_FtcCapabilities.ACCEPT_UPLOAD, "Settings", "cfg") { Validate = data => data[0] == 0x01 },
        };
        var responder = new ScriptedFileTransferModule(files, timing ?? new FtcTiming { TransferBlockSize = 100, AccumulatedByteCount = 100, AccumulatedByteDelayTime = 1 });
        var generated = new MockGeneratedDevice1(uid, new IModule[] { responder });
        await Wait.UntilAsync(() => generated.IsInitialized);
        var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        var module = remote.Modules.OfType<FileTransferModule>().Single();
        await Wait.UntilAsync(() => module.FileList.Count == 4);
        Assert.That(module.FileList, Has.Count.EqualTo(4));
        return new Setup { Generated = generated, Responder = responder, Remote = remote, Module = module, Uid = uid };
    }

    private static byte[] firmware(int length) => Enumerable.Range(0, length).Select(i => (byte)(i * 7 + 1)).ToArray();

    private static bool isRequest(RDMMessage m, ERDM_Command command, ERDM_Parameter parameter) => m.Command == command && m.Parameter == parameter;

    /// <summary>An ACK with <paramref name="payload"/> as the responder would send it.</summary>
    private static RDMMessage reply(RDMMessage request, object payload)
    {
        var bag = new ParameterBag(request.Parameter);
        var command = request.Command | ERDM_Command.RESPONSE;
        var branch = DataTreeBranch.FromObject(payload, null, bag, command);
        var data = request.Command == ERDM_Command.GET_COMMAND ? MetadataFactory.GetResponseMessageData(bag, branch) : MetadataFactory.SetResponseMessageData(bag, branch);
        return new RDMMessage
        {
            DestUID = request.SourceUID,
            SourceUID = request.DestUID,
            SubDevice = request.SubDevice,
            Parameter = request.Parameter,
            Command = command,
            ParameterData = data.FirstOrDefault() ?? Array.Empty<byte>(),
        };
    }
    /// <summary>A download packet with its PacketCRC (the file has GENERATE_PACKETCRC).</summary>
    private static RDMMessage replyWithPacketCrc(RDMMessage request, FtcTransferDownloadResponse payload)
    {
        ushort crc = FtcCrc.CalculatePacketCrc(reply(request, payload).ParameterData);
        return reply(request, new FtcTransferDownloadResponse((byte)payload.ResponseStatus, payload.ResponseData, payload.SessionId, payload.Data, crc));
    }
    /// <summary>A responder that does not take the request (no FTC answer the controller can use).</summary>
    private static RDMMessage refuse(RDMMessage request) => new RDMMessage(ERDM_NackReason.HARDWARE_FAULT)
    {
        DestUID = request.SourceUID,
        SourceUID = request.DestUID,
        SubDevice = request.SubDevice,
        Parameter = request.Parameter,
        Command = request.Command | ERDM_Command.RESPONSE,
    };
    private static FtcTransferUploadResponse uploadStatus(ERDM_FtcResponseStatus status, uint data, uint offset) => new FtcTransferUploadResponse((byte)status, data, offset);
    private static FtcCommitResponse commitStatus(RDMMessage request, ERDM_FtcResponseStatus status, uint data = 0)
        => new FtcCommitResponse((byte)status, data, false, false, 0, request.DestUID);
    private static FtcTransferDownloadResponse downloadStatus(ERDM_FtcResponseStatus status, uint data, byte session)
        => new FtcTransferDownloadResponse((byte)status, data, session, Array.Empty<byte>(), 0);
    private static byte sessionOf(RDMMessage request) => request.ParameterData[0];
    private static ERDM_FtcDownloadCommand downloadCommandOf(RDMMessage request) => (ERDM_FtcDownloadCommand)request.ParameterData[1];

    private static async Task<FtcTransferResult> uploadWith(Setup s, Func<RDMMessage, Func<RDMMessage>, RDMMessage?> script, byte[] file, byte fileId = 1, bool commit = true)
    {
        s.Responder.Script = script;
        try
        {
            return await s.Module.UploadAsync(fileId, file, commit: commit);
        }
        finally
        {
            s.Responder.Script = null;
        }
    }
    private static async Task<FtcTransferResult> downloadWith(Setup s, Func<RDMMessage, Func<RDMMessage>, RDMMessage?> script, byte fileId = 2, byte[]? key = null)
    {
        s.Responder.Script = script;
        try
        {
            return await s.Module.DownloadAsync(fileId, key);
        }
        finally
        {
            s.Responder.Script = null;
        }
    }
    private static void assertFailed(FtcTransferResult result, ERDM_FtcResponseStatus? status, Setup s)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Success, Is.False, result.Message);
            Assert.That(result.State, Is.EqualTo(EFtcTransferState.Failed));
            Assert.That(result.Status, Is.EqualTo(status), result.Message);
            Assert.That(result.Message, Is.Not.Empty);
            Assert.That(s.Module.State, Is.EqualTo(EFtcTransferState.Failed));
            Assert.That(s.Module.SessionId, Is.Zero, "the transfer is over");
        }
    }

    /// <summary>The device has several files, the bootloader switch, the cancel without a transfer.</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestUpload_ChooseFileBootloaderAndCancel()
    {
        using var s = await create(0x7B70);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(s.Module.RemoteUID, Is.EqualTo(s.Uid));
            Assert.That(await s.Module.CancelAsync(0), Is.False, "no SessionID");
            Assert.That(await s.Module.CancelAsync(), Is.True, "FTC_CANCEL of every session");
        }
        Assert.That(async () => await s.Module.UploadAsync(1, Array.Empty<byte>()), Throws.ArgumentException);
        Assert.That(async () => await s.Module.UploadAsync(1, null!), Throws.ArgumentException);

        assertFailed(await s.Module.UploadAsync(0, firmware(10)), ERDM_FtcResponseStatus.STATUS_OK, s);
        assertFailed(await s.Module.DownloadAsync(0), ERDM_FtcResponseStatus.STATUS_OK, s);

        // SWITCH_TO_BOOTLOADER: the controller waits the time in ResponseData and initiates again
        var states = new List<EFtcTransferState>();
        s.Module.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FileTransferModule.State))
                lock (states) states.Add(s.Module.State);
        };
        int switched = 0;
        byte[] file = firmware(250);
        var result = await uploadWith(s, (m, next) =>
            isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE) && switched++ == 0
                ? reply(m, new FtcInitiateResponse(ERDM_FtcResponseStatus.SWITCH_TO_BOOTLOADER, 5, sessionOf(m), 1, 1, 0, 0, ERDM_FtcCapabilities.NONE, 0, 100, 0, 0, 0, 0, 0, 0))
                : null, file);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.State, Is.EqualTo(EFtcTransferState.Completed));
            Assert.That(switched, Is.EqualTo(2), "initiated again after the switch");
            Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file));
            Assert.That(s.Module.TransferParameters.AccumulatedByteCount, Is.EqualTo(100));
            Assert.That(s.Module.BytesTransferred, Is.EqualTo(250));
            Assert.That(s.Module.TotalBytes, Is.EqualTo(250));
            Assert.That(s.Module.LastStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
        }
        lock (states)
            Assert.That(states, Is.SupersetOf(new[] { EFtcTransferState.Initiating, EFtcTransferState.WaitingInitialDelay, EFtcTransferState.Transferring,
                EFtcTransferState.Validating, EFtcTransferState.Committing, EFtcTransferState.Completed }));

        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE) ? refuse(m) : null, file), null, s);
    }

    /// <summary>E1.37-4 12.1.3: STATUS_IN_PROGRESS while uploading; the controller asks with GET:FTC_TRANSFER_UPLOAD where to continue.</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestUpload_InProgress()
    {
        using var s = await create(0x7B71);
        byte[] file = firmware(250);

        // the first packet: in progress, not taken; the first poll: still in progress
        int sets = 0, gets = 0;
        var result = await uploadWith(s, (m, next) =>
        {
            if (isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) && sets++ == 0)
                return reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 2, 0));
            if (isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) && gets++ == 0)
                return reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 1, 0));
            return null;
        }, file);
        Assert.That(result.Success, Is.True, result.Message);
        Assert.That(gets, Is.EqualTo(2));
        Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file));

        // the last packet is taken, the answer is in progress: the poll tells the transfer is complete
        file = firmware(150);
        result = await uploadWith(s, (m, next) =>
        {
            if (isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) && m.ParameterData.Length < 100)
            {
                var taken = (FtcTransferUploadResponse)next().Value;
                return reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 1, taken.DataOffset));
            }
            return null;
        }, file);
        Assert.That(result.Success, Is.True, result.Message);
        Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file));

        var refused = await uploadWith(s, (m, next) =>
            isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) ? reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 1, 0))
            : isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) ? reply(m, uploadStatus(ERDM_FtcResponseStatus.WRITE_PROTECT, 7, 0))
            : null, file);
        assertFailed(refused, ERDM_FtcResponseStatus.WRITE_PROTECT, s);
        Assert.That(refused.ResponseData, Is.EqualTo(7));

        var silent = await uploadWith(s, (m, next) =>
            isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) ? reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 1, 0))
            : isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) ? refuse(m)
            : null, file);
        assertFailed(silent, null, s);
        Assert.That(await s.Module.GetTransferParametersAsync(1), Has.Property(nameof(FtcInitiateResponse.SessionId)).Zero, "the failed transfer was cancelled at the responder");
    }

    /// <summary>E1.37-4 12.1: PACKET_CRC_ERROR and OFFSET_ERROR are repeated (3 times at most), other errors end the transfer.</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestUpload_ErrorsOfTheTransfer()
    {
        using var s = await create(0x7B72);
        byte[] file = firmware(250);

        int crcErrors = 0;
        var result = await uploadWith(s, (m, next) =>
            isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) && crcErrors++ == 1
                ? reply(m, uploadStatus(ERDM_FtcResponseStatus.PACKET_CRC_ERROR, 0x12345678, 100)) : null, file);
        Assert.That(result.Success, Is.True, result.Message);
        Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file), "the packet was sent again");

        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD)
            ? reply(m, uploadStatus(ERDM_FtcResponseStatus.PACKET_CRC_ERROR, 1, 0)) : null, file), ERDM_FtcResponseStatus.PACKET_CRC_ERROR, s);

        // the responder expects the data from offset 0 again
        int offsetErrors = 0;
        result = await uploadWith(s, (m, next) =>
        {
            if (isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) && offsetErrors++ == 1)
            {
                next();
                return reply(m, uploadStatus(ERDM_FtcResponseStatus.OFFSET_ERROR, 100, 100));
            }
            return null;
        }, file);
        Assert.That(result.Success, Is.True, result.Message);
        Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file));

        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD)
            ? reply(m, uploadStatus(ERDM_FtcResponseStatus.OFFSET_ERROR, 9999, 0)) : null, file), ERDM_FtcResponseStatus.OFFSET_ERROR, s);
        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD)
            ? reply(m, uploadStatus(ERDM_FtcResponseStatus.E137_LOCKACTIVE, 0, 0)) : null, file), ERDM_FtcResponseStatus.E137_LOCKACTIVE, s);
        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD)
            ? reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_OK, 0, 0)) : null, file), ERDM_FtcResponseStatus.STATUS_OK, s);
        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD)
            ? reply(m, uploadStatus(ERDM_FtcResponseStatus.STATUS_OK, 0, (uint)file.Length)) : null, file), ERDM_FtcResponseStatus.STATUS_OK, s);
        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD) ? refuse(m) : null, file), null, s);

        var notCompatible = await s.Module.UploadAsync(4, new byte[] { 0x02 });
        assertFailed(notCompatible, ERDM_FtcResponseStatus.VALIDATION_ERROR, s);
    }

    /// <summary>E1.37-4 13.3: the validation (GET:FTC_COMMIT) and the commit (SET:FTC_COMMIT).</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestUpload_ValidationAndCommit()
    {
        using var s = await create(0x7B73);
        byte[] file = firmware(120);

        int polls = 0;
        var validated = await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_COMMIT) && polls++ == 0
            ? reply(m, commitStatus(m, ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 1)) : null, file, commit: false);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(validated.Success, Is.True, validated.Message);
            Assert.That(validated.State, Is.EqualTo(EFtcTransferState.Validated), "without commit the upload stops validated");
            Assert.That(validated.FileCrc, Is.EqualTo(FtcCrc.Calculate(file)));
            Assert.That(s.Module.State, Is.EqualTo(EFtcTransferState.Validated));
            Assert.That(s.Responder.Files[0].Content, Is.Null, "not committed");
        }

        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_COMMIT) ? refuse(m) : null, file, commit: false), null, s);

        // a device without GET:FTC_COMMIT is committed after the validation delay
        var committed = await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_COMMIT) ? refuse(m) : null, file);
        Assert.That(committed.Success, Is.True, committed.Message);
        Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file));

        assertFailed(await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_COMMIT) ? refuse(m) : null, firmware(30)), null, s);
        var refused = await uploadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_COMMIT)
            ? reply(m, commitStatus(m, ERDM_FtcResponseStatus.WRITE_PROTECT, 3)) : null, firmware(30));
        assertFailed(refused, ERDM_FtcResponseStatus.WRITE_PROTECT, s);
        Assert.That(refused.ResponseData, Is.EqualTo(3));
    }

    /// <summary>A cancelled transfer cancels the session at the responder; the wait for the commit time ends without FTC_CANCEL.</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestUpload_Cancelled()
    {
        using var s = await create(0x7B74, new FtcTiming { TransferBlockSize = 50, InterPacketDelayTime = 100, CommitTime = 20000 });
        byte[] file = firmware(500);

        using (var cts = new CancellationTokenSource())
        {
            s.Module.PropertyChanged += cancelAfterFirstPacket;
            void cancelAfterFirstPacket(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(FileTransferModule.BytesTransferred) && s.Module.BytesTransferred > 0)
                    cts.Cancel();
            }
            var result = await s.Module.UploadAsync(1, file, ct: cts.Token);
            s.Module.PropertyChanged -= cancelAfterFirstPacket;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Success, Is.False);
                Assert.That(result.State, Is.EqualTo(EFtcTransferState.Cancelled));
                Assert.That(s.Module.State, Is.EqualTo(EFtcTransferState.Cancelled));
                Assert.That((await s.Module.GetTransferParametersAsync(1)).SessionId, Is.Zero, "FTC_CANCEL was sent");
            }
        }

        byte[] small = firmware(40);
        using (var cts = new CancellationTokenSource())
        {
            s.Module.PropertyChanged += cancelWhileCommitting;
            void cancelWhileCommitting(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(FileTransferModule.State) && s.Module.State == EFtcTransferState.WaitingCommitTime)
                    cts.Cancel();
            }
            var started = DateTime.UtcNow;
            var result = await s.Module.UploadAsync(1, small, ct: cts.Token);
            s.Module.PropertyChanged -= cancelWhileCommitting;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Success, Is.True, result.Message);
                Assert.That(result.State, Is.EqualTo(EFtcTransferState.Completed), "the commit is done, only the waiting stops");
                Assert.That(result.CommitTime, Is.EqualTo(20000));
                Assert.That(DateTime.UtcNow - started, Is.LessThan(TimeSpan.FromSeconds(15)));
                Assert.That(s.Responder.Files[0].Content, Is.EqualTo(small));
            }
        }

        using (var cts = new CancellationTokenSource())
        {
            s.Module.PropertyChanged += cancelDownload;
            void cancelDownload(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(FileTransferModule.BytesTransferred) && s.Module.BytesTransferred > 0)
                    cts.Cancel();
            }
            var result = await s.Module.DownloadAsync(2, ct: cts.Token);
            s.Module.PropertyChanged -= cancelDownload;
            Assert.That(result.State, Is.EqualTo(EFtcTransferState.Cancelled));
            Assert.That((await s.Module.GetTransferParametersAsync(2, true)).SessionId, Is.Zero, "FTC_CANCEL was sent");
        }
    }

    /// <summary>E1.37-4 13.6: a download whose packet is broken or late is asked for again; a download key; no FileCRC.</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestDownload_PacketsAndKey()
    {
        using var s = await create(0x7B75);

        var keyed = await s.Module.DownloadAsync(3, KEY);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(keyed.Success, Is.True, keyed.Message);
            Assert.That(keyed.Data, Is.EqualTo(KEYED_CONTENT));
            Assert.That(keyed.Status, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE), "no FileCRC to check");
            Assert.That(keyed.FileCrc, Is.Null);
        }
        assertFailed(await s.Module.DownloadAsync(3), ERDM_FtcResponseStatus.DOWNLOAD_KEY_REQUIRED, s);
        assertFailed(await downloadWith(s, (m, next) => isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE) ? refuse(m) : null), null, s);

        // a packet with a wrong PacketCRC: RESEND_LAST_PACKET
        int packets = 0;
        var commands = new List<ERDM_FtcDownloadCommand>();
        var result = await downloadWith(s, (m, next) =>
        {
            if (!isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD))
                return null;
            lock (commands) commands.Add(downloadCommandOf(m));
            var answer = next();
            if (downloadCommandOf(m) != ERDM_FtcDownloadCommand.GET_NEXT_PACKET || packets++ != 1)
                return answer;
            var value = (FtcTransferDownloadResponse)answer.Value;
            return reply(m, new FtcTransferDownloadResponse((byte)value.ResponseStatus, value.ResponseData, value.SessionId, value.Data, (ushort)(value.PacketCrc ^ 0x00FF)));
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.Data, Is.EqualTo(LOG_CONTENT));
            Assert.That(commands, Does.Contain(ERDM_FtcDownloadCommand.RESEND_LAST_PACKET));
        }

        assertFailed(await downloadWith(s, (m, next) =>
        {
            if (!isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD) || downloadCommandOf(m) == ERDM_FtcDownloadCommand.GET_FILE_CRC)
                return null;
            var value = (FtcTransferDownloadResponse)next().Value;
            return reply(m, new FtcTransferDownloadResponse((byte)value.ResponseStatus, value.ResponseData, value.SessionId, value.Data, (ushort)(value.PacketCrc ^ 0x00FF)));
        }), null, s);
        assertFailed(await downloadWith(s, (m, next) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD) ? refuse(m) : null), null, s);

        int late = 0;
        result = await downloadWith(s, (m, next) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD) && late++ == 0
            ? replyWithPacketCrc(m, downloadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 2, sessionOf(m))) : null);
        Assert.That(result.Success, Is.True, result.Message);
        Assert.That(result.Data, Is.EqualTo(LOG_CONTENT));

        assertFailed(await downloadWith(s, (m, next) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD)
            ? replyWithPacketCrc(m, downloadStatus(ERDM_FtcResponseStatus.MODAL_ERROR, 0, sessionOf(m))) : null), ERDM_FtcResponseStatus.MODAL_ERROR, s);
    }

    /// <summary>E1.37-4 13.6: the FileCRC of a download (FTC_TD_GET_FILE_CRC); a wrong one starts the download again (3 times at most).</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestDownload_FileCrc()
    {
        using var s = await create(0x7B76);
        bool isFileCrc(RDMMessage m) => isRequest(m, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_TRANSFER_DOWNLOAD) && downloadCommandOf(m) == ERDM_FtcDownloadCommand.GET_FILE_CRC;

        int polls = 0;
        var result = await downloadWith(s, (m, next) => isFileCrc(m) && polls++ == 0 ? reply(m, downloadStatus(ERDM_FtcResponseStatus.STATUS_IN_PROGRESS, 1, sessionOf(m))) : null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.FileCrc, Is.EqualTo(FtcCrc.Calculate(LOG_CONTENT)));
            Assert.That(polls, Is.EqualTo(2));
        }

        result = await downloadWith(s, (m, next) => isFileCrc(m) ? reply(m, downloadStatus(ERDM_FtcResponseStatus.FILE_CRC_NOT_SUPPORTED, 0, sessionOf(m))) : null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.Status, Is.EqualTo(ERDM_FtcResponseStatus.FILE_CRC_NOT_SUPPORTED));
            Assert.That(result.Data, Is.EqualTo(LOG_CONTENT));
        }

        assertFailed(await downloadWith(s, (m, next) => isFileCrc(m) ? refuse(m) : null), null, s);
        assertFailed(await downloadWith(s, (m, next) => isFileCrc(m) ? reply(m, downloadStatus(ERDM_FtcResponseStatus.MODAL_ERROR, 0, sessionOf(m))) : null),
            ERDM_FtcResponseStatus.MODAL_ERROR, s);

        int before = s.Responder.Initiates;
        var wrong = await downloadWith(s, (m, next) => isFileCrc(m) ? reply(m, downloadStatus(ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC, 0x1234, sessionOf(m))) : null);
        assertFailed(wrong, ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC, s);
        Assert.That(wrong.ResponseData, Is.EqualTo(0x1234u));
        Assert.That(s.Responder.Initiates - before, Is.EqualTo(AbstractFileTransferModule.MaxRetries + 1), "started again 3 times");
    }

    /// <summary>A SET:FTC_COMMIT without an answer is not sent again: the device may have taken the file already.</summary>
    [Test, Retry(2), MaxTime(120000)]
    public async Task TestUpload_CommitWithoutAnswerIsSentOnce()
    {
        using var s = await create(0x7B77);
        byte[] file = firmware(150);
        int commits = 0;
        var result = await uploadWith(s, (m, next) =>
        {
            if (!isRequest(m, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_COMMIT))
                return null;
            Interlocked.Increment(ref commits);
            next(); // the device takes the file, its answer does not arrive
            return refuse(m);
        }, file);
        Assert.That(result.Success, Is.False, result.Message);
        Assert.That(commits, Is.EqualTo(1), "committed once");
        Assert.That(s.Responder.Files[0].Content, Is.EqualTo(file));
    }
}
