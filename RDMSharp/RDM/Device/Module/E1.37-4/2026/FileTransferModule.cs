using Microsoft.Extensions.Logging;
using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>The steps of a transfer by <see cref="FileTransferModule"/> (controller side).</summary>
public enum EFtcTransferState
{
    Idle,
    Initiating,
    /// <summary>The Initial Delay Time of the responder.</summary>
    WaitingInitialDelay,
    Transferring,
    /// <summary>The upload is complete, the responder validates it (Validation Delay Time, GET:FTC_COMMIT while IN_PROGRESS).</summary>
    Validating,
    /// <summary>The upload is validated and not committed (an upload that does not commit stops here).</summary>
    Validated,
    Committing,
    /// <summary>The responder takes the file, it is offline for up to the commit time.</summary>
    WaitingCommitTime,
    /// <summary>The download is complete, the FileCRC of the responder is asked for and checked.</summary>
    CheckingFileCrc,
    Completed,
    Cancelled,
    Failed,
}

/// <summary>The outcome of an upload or download by <see cref="FileTransferModule"/>.</summary>
public sealed record FtcTransferResult(
    bool Success,
    EFtcTransferState State,
    ERDM_FtcResponseStatus? Status = null,
    uint ResponseData = 0,
    string Message = null,
    byte[] Data = null,
    uint CommitTime = 0,
    UID? ExpectedUid = null,
    ushort? FileCrc = null);

/// <summary>The six parameters of File Transfer Control: those of the standard (<see cref="Standard"/>) or of a manufacturer with the same Parameter Data.</summary>
public sealed record FtcParameterSet(
    ERDM_Parameter Initiate,
    ERDM_Parameter TransferUpload,
    ERDM_Parameter TransferDownload,
    ERDM_Parameter Commit,
    ERDM_Parameter Cancel,
    ERDM_Parameter FileList)
{
    /// <summary>FTC_INITIATE, FTC_TRANSFER_UPLOAD, FTC_TRANSFER_DOWNLOAD, FTC_COMMIT, FTC_CANCEL and FTC_FILELIST of E1.37-4.</summary>
    public static readonly FtcParameterSet Standard = new FtcParameterSet(
        ERDM_Parameter.FTC_INITIATE,
        ERDM_Parameter.FTC_TRANSFER_UPLOAD,
        ERDM_Parameter.FTC_TRANSFER_DOWNLOAD,
        ERDM_Parameter.FTC_COMMIT,
        ERDM_Parameter.FTC_CANCEL,
        ERDM_Parameter.FTC_FILELIST);

    public ERDM_Parameter[] All => new[] { Initiate, TransferUpload, Commit, Cancel, FileList, TransferDownload };
}

/// <summary>File Transfer Control with the parameters of E1.37-4 (<see cref="FtcParameterSet.Standard"/>).</summary>
public sealed class FileTransferModule : AbstractFileTransferModule
{
    /// <summary>A generated device with <paramref name="files"/>.</summary>
    public FileTransferModule(IEnumerable<FtcFile> files, FtcTiming timing = null) : base(FtcParameterSet.Standard, "FileTransfer", files, timing)
    {
    }

    /// <summary>A remote device.</summary>
    public FileTransferModule(AbstractRemoteRDMDevice device) : base(FtcParameterSet.Standard, device, "FileTransfer")
    {
    }
}

/// <summary>
/// File Transfer Control (E1.37-4): uploads files to a device (e.g. firmware) and downloads files from it. The parameters are those of
/// <see cref="FtcParameters"/>: a manufacturer whose devices use other parameters with the Parameter Data of the standard derives its own
/// module (the defines of its parameters are those of the standard, see <see cref="MetadataFactory.RegisterPayloadOfStandardParameter"/>).
/// <para>
/// A generated device answers FTC_INITIATE, FTC_TRANSFER_UPLOAD, FTC_COMMIT, FTC_CANCEL and FTC_TRANSFER_DOWNLOAD for its <see cref="FtcFile"/>s
/// (FTC_FILELIST is answered from its value). An upload that is committed (not in test mode) becomes the content of the file and is
/// handed to <see cref="FileCommitted"/>. A session that sees no FTC message for 10 minutes is dropped.
/// </para>
/// <para>
/// A remote device transfers with <see cref="UploadAsync"/> and <see cref="DownloadAsync"/>: it keeps the delays the responder asks for,
/// sends a packet again on a CRC error (3 times at most), continues from the offset the responder expects and cancels the session if the
/// transfer fails or is cancelled. The progress is in <see cref="State"/>, <see cref="BytesTransferred"/> and <see cref="TotalBytes"/>.
/// </para>
/// </summary>
public abstract class AbstractFileTransferModule : AbstractParameterIDModule
{
    public const byte VersionMajor = 1;
    public const byte VersionMinor = 0;
    public const byte NoFileId = 0x00;
    public const byte MultipleFileIds = 0xFF;
    public const byte SessionIdAll = 0xFF;
    public const int MaxRetries = 3;
    public const uint MaxDelayTime = 0x00400000;
    public const byte MaxUploadBlockSize = 224;
    public const byte MaxDownloadBlockSize = 223;
    /// <summary>
    /// The largest upload a generated device takes for a file without a <see cref="FtcFile.MaximumSize"/>: the file is held in memory,
    /// a SET:FTC_INITIATE with any size must not take the memory of the host.
    /// </summary>
    public const uint DefaultMaximumUploadSize = 64 * 1024 * 1024;
    public static readonly TimeSpan FailsafeTime = TimeSpan.FromMinutes(10);

    /// <summary>The parameters the module uses.</summary>
    public FtcParameterSet FtcParameters { get; }

    public override string DisplayName => "File Transfer";

    #region Files (both sides)
    private readonly List<FtcFile> files = new List<FtcFile>();
    /// <summary>The files of a generated device.</summary>
    public IReadOnlyList<FtcFile> Files => files.AsReadOnly();

    private FtcFileListEntry[] fileList = Array.Empty<FtcFileListEntry>();
    /// <summary>The files of FTC_FILELIST (a remote device that supports it, or the files of a generated device).</summary>
    public IReadOnlyList<FtcFileListEntry> FileList => fileList;
    #endregion

    /// <summary>The upload of <see cref="FtcFile"/> taken by SET:FTC_COMMIT (generated device, not in test mode).</summary>
    public event EventHandler<FtcFileCommittedEventArgs> FileCommitted;

    public FtcTiming Timing { get; }

    /// <summary>A generated device with <paramref name="files"/>.</summary>
    protected AbstractFileTransferModule(FtcParameterSet ftcParameters, string name, IEnumerable<FtcFile> files, FtcTiming timing = null)
        : base(name, (ftcParameters ?? throw new ArgumentNullException(nameof(ftcParameters))).All)
    {
        FtcParameters = ftcParameters;
        this.files.AddRange(files ?? throw new ArgumentNullException(nameof(files)));
        if (this.files.Count == 0)
            throw new ArgumentException("At least one file", nameof(files));
        if (this.files.GroupBy(f => f.FileId).Any(g => g.Count() > 1))
            throw new ArgumentException("A FileID only once", nameof(files));
        Timing = timing ?? new FtcTiming();
        if (Timing.TransferBlockSize is 0 or > MaxUploadBlockSize)
            throw new ArgumentOutOfRangeException(nameof(timing), $"The TransferBlockSize is 1 to {MaxUploadBlockSize}");
        fileList = this.files.Select(toEntry).ToArray();
    }

    /// <summary>A remote device.</summary>
    protected AbstractFileTransferModule(FtcParameterSet ftcParameters, AbstractRemoteRDMDevice device, string name)
        : base(device, name, (ftcParameters ?? throw new ArgumentNullException(nameof(ftcParameters))).All)
    {
        FtcParameters = ftcParameters;
    }

    /// <summary>
    /// The FTC version a generated device answers with (default <see cref="VersionMajor"/>.<see cref="VersionMinor"/>), e.g. 0.3 to act like a
    /// device built on a draft of the standard: a request of another major version is answered with FTCVERSION_ERROR and this version.
    /// </summary>
    public byte ResponderVersionMajor { get; init; } = VersionMajor;
    /// <inheritdoc cref="ResponderVersionMajor"/>
    public byte ResponderVersionMinor { get; init; } = VersionMinor;

    private (byte Major, byte Minor) version = (VersionMajor, VersionMinor);
    /// <summary>
    /// The FTC version the requests to the responder carry: <see cref="VersionMajor"/>.<see cref="VersionMinor"/> until the responder answers
    /// FTCVERSION_ERROR with the version it speaks (a device built on a draft of the standard, e.g. 0.3), then that one.
    /// </summary>
    public string RequestVersion => $"{version.Major}.{version.Minor}";

    /// <summary>The version a responder names with FTCVERSION_ERROR (ResponseData: major &lt;&lt; 16 | minor), <c>false</c> for none or the one tried.</summary>
    private bool takeVersionOf(FtcInitiateResponse response)
    {
        if (response?.ResponseStatus != ERDM_FtcResponseStatus.FTCVERSION_ERROR || response.ResponseData == 0)
            return false;
        var named = ((byte)(response.ResponseData >> 16), (byte)response.ResponseData);
        if (named == version)
            return false;
        Logger?.LogInformation($"FTC of {ParentRemoteDevice?.UID}: the responder speaks version {named.Item1}.{named.Item2}, not {version.Major}.{version.Minor}");
        version = named;
        OnPropertyChanged(nameof(RequestVersion));
        return true;
    }

    private static FtcFileListEntry toEntry(FtcFile file) => new FtcFileListEntry(file.FileId, file.Capabilities, file.Description, file.Suffix);

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        device.setParameterValue(FtcParameters.FileList, fileList);
        // the failsafe ends a forgotten session also when no request comes any more
        failsafeTimer = new Timer(_ => checkFailsafe(), null, FailsafeCheckInterval, FailsafeCheckInterval);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter != FtcParameters.FileList)
            return;
        var entries = newValue switch
        {
            FtcFileListEntry[] array => array,
            FtcFileListEntry entry => new[] { entry },
            _ => null,
        };
        if (entries is null)
            return;
        fileList = entries;
        OnPropertyChanged(nameof(FileList));
    }

    #region Generated device (responder)
    private enum ESessionState { Idle, Uploading, Validated, ValidationFailed, Downloading, DownloadComplete }

    private sealed class Session
    {
        public byte Id;
        public FtcFile File;
        public bool TestMode;
        public bool Download;
        public ESessionState State;
        public DateTime LastActivity = DateTime.UtcNow;
        // upload
        public uint FileSize;
        public ushort FileCrc;
        public byte[] Data;
        public uint NextOffset;
        public uint LastOffset;
        public ushort LastPacketCrc;
        public int LastLength = -1;
        public ushort CalculatedFileCrc;
        public ERDM_FtcResponseStatus FailedStatus;
        public uint FailedData;
        // download
        public uint DownloadPosition;
        public uint LastChunkOffset;
        public byte[] LastChunk;
        public ERDM_FtcResponseStatus LastChunkStatus;
    }

    private readonly object sessionLock = new object();
    private Session session;

    /// <summary>How often a generated device checks whether the open session has to be dropped by the failsafe (Section 8.5).</summary>
    public static readonly TimeSpan FailsafeCheckInterval = TimeSpan.FromSeconds(10);
    private Timer failsafeTimer;

    private void checkFailsafe()
    {
        try
        {
            lock (sessionLock)
                dropIdleSession();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "FTC failsafe check failed");
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is null)
            return false;
        var p = FtcParameters;
        // FTC_FILELIST: from its value
        bool handled = parameter == p.Initiate || parameter == p.TransferUpload || parameter == p.Commit
            || parameter == p.Cancel || parameter == p.TransferDownload;
        return handled && command is ERDM_Command.GET_COMMAND or ERDM_Command.SET_COMMAND;
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        // FTC is a matter of the root device (Section 5.8)
        if (message.SubDevice != SubDevice.Root)
            return nack(message, ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE);
        lock (sessionLock)
        {
            dropIdleSession();
            // any FTC Parameter Message restarts the 10 minutes of the failsafe, not only the ones of the session (Section 8.5)
            if (session is not null)
                session.LastActivity = DateTime.UtcNow;
            var p = FtcParameters;
            var parameter = message.Parameter;
            bool get = message.Command == ERDM_Command.GET_COMMAND, set = message.Command == ERDM_Command.SET_COMMAND;
            if (parameter == p.Initiate && get) return getInitiate(message);
            if (parameter == p.Initiate && set) return setInitiate(message);
            if (parameter == p.TransferUpload && set) return setTransferUpload(message);
            if (parameter == p.TransferUpload && get) return getTransferUpload(message);
            if (parameter == p.Commit) return commit(message);
            if (parameter == p.Cancel && set) return cancel(message);
            if (parameter == p.TransferDownload && get) return transferDownload(message);
            return nack(message, ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);
        }
    }

    /// <summary>The failsafe (Section 8.5): a session without FTC messages for 10 minutes is cancelled.</summary>
    private void dropIdleSession()
    {
        if (session is not null && DateTime.UtcNow - session.LastActivity > FailsafeTime)
        {
            Logger?.LogInformation($"FTC session {session.Id} dropped after {FailsafeTime.TotalMinutes} minutes without FTC messages");
            session = null;
        }
    }

    private static uint pair(int upper, int lower) => ((uint)(upper & 0xFFFF) << 16) | (uint)(lower & 0xFFFF);

    /// <summary>The file of a FileID: 0 is the only file; <c>null</c> if there is none (UNSUPPORTED_FILEID, or several files for 0).</summary>
    private FtcFile fileOf(byte fileId)
    {
        if (fileId == NoFileId)
            return files.Count == 1 ? files[0] : null;
        return files.FirstOrDefault(f => f.FileId == fileId);
    }
    private byte supportedFileId => files.Count == 1 ? files[0].FileId : MultipleFileIds;

    private FtcInitiateResponse initiateResponse(ERDM_FtcResponseStatus status, uint data, byte sessionId, byte fileId, FtcFile file, bool download, uint fileSize, uint dataOffset)
    {
        var capabilities = file?.Capabilities ?? files.Aggregate(ERDM_FtcCapabilities.NONE, (c, f) => c | f.Capabilities);
        byte blockSize = download ? Math.Min(Timing.TransferBlockSize, MaxDownloadBlockSize) : Timing.TransferBlockSize;
        return new FtcInitiateResponse(status, data, sessionId, fileId, ResponderVersionMajor, ResponderVersionMinor, fileSize, capabilities, dataOffset, blockSize,
            Timing.InitialDelayTime, Timing.InterPacketDelayTime,
            download ? 0 : Timing.AccumulatedByteCount, download ? (ushort)0 : Timing.AccumulatedByteDelayTime,
            Timing.ValidationDelayTime, download ? (ushort)0 : Timing.MaxInterPacketDelayTime);
    }

    private RDMMessage getInitiate(RDMMessage message)
    {
        if (message.Value is not FtcInitiateGetRequest request)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        if (request.SessionId != 0)
            return respond(message, initiateResponse(ERDM_FtcResponseStatus.SESSIONID_MISMATCH, pair(request.SessionId, 0), 0, request.FileId, null, request.Download, 0, 0));
        if (request.VersionMajor != ResponderVersionMajor)
            return respond(message, initiateResponse(ERDM_FtcResponseStatus.FTCVERSION_ERROR, pair(ResponderVersionMajor, ResponderVersionMinor), 0, request.FileId, null, request.Download, 0, 0));
        // an active session: its SessionID, FileID and offset (a controller can continue it)
        if (session is Session s)
        {
            uint offset = s.Download ? s.LastChunkOffset : s.NextOffset;
            uint size = s.Download ? (uint)(s.File.Content?.Length ?? 0) : s.FileSize;
            return respond(message, initiateResponse(ERDM_FtcResponseStatus.STATUS_OK, 0, s.Id, s.File.FileId, s.File, s.Download, size, offset));
        }
        FtcFile file = fileOf(request.FileId);
        if (file is null && request.FileId != NoFileId)
            return respond(message, initiateResponse(ERDM_FtcResponseStatus.UNSUPPORTED_FILEID, pair(request.FileId, supportedFileId), 0, supportedFileId, null, request.Download, 0, 0));
        uint fileSize = file is null ? 0 : request.Download ? (uint)(file.Content?.Length ?? 0) : file.MaximumSize;
        return respond(message, initiateResponse(ERDM_FtcResponseStatus.STATUS_OK, 0, 0, file?.FileId ?? MultipleFileIds, file, request.Download, fileSize, 0));
    }

    private RDMMessage setInitiate(RDMMessage message)
    {
        if (message.Value is not FtcInitiateSetRequest request)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        FtcInitiateResponse refuse(ERDM_FtcResponseStatus status, uint data, FtcFile file = null)
            => initiateResponse(status, data, request.SessionId, file?.FileId ?? request.FileId, file, request.Download, request.FileSize, 0);

        // a SessionID outside 0x01 - 0xFE (Section 11.1) is answered with ACK and SESSIONID_MISMATCH, not with a NACK (Section 8.8);
        // the response does not repeat it as a session (it carries none), the ResponseData names it
        if (request.SessionId == 0 || request.SessionId == SessionIdAll)
            return respond(message, initiateResponse(ERDM_FtcResponseStatus.SESSIONID_MISMATCH, pair(request.SessionId, 0), 0, request.FileId, null, request.Download, request.FileSize, 0));
        if (FtcCrc.CalculatePacketCrc(message.ParameterData) != request.PacketCrc
            && files.Any(f => f.Capabilities.HasFlag(ERDM_FtcCapabilities.PROCESS_PACKETCRC)))
            return respond(message, refuse(ERDM_FtcResponseStatus.PACKET_CRC_ERROR, pair(request.PacketCrc, FtcCrc.CalculatePacketCrc(message.ParameterData))));
        if (request.VersionMajor != ResponderVersionMajor)
            return respond(message, refuse(ERDM_FtcResponseStatus.FTCVERSION_ERROR, pair(ResponderVersionMajor, ResponderVersionMinor)));

        // a new SET:FTC_INITIATE ends a session that is still open
        session = null;

        FtcFile file = fileOf(request.FileId);
        if (file is null)
        {
            if (request.FileId == NoFileId) // several files: the controller has to choose one (FTC_FILELIST)
                return respond(message, initiateResponse(ERDM_FtcResponseStatus.STATUS_OK, 0, request.SessionId, MultipleFileIds, null, request.Download, request.FileSize, 0));
            return respond(message, refuse(ERDM_FtcResponseStatus.UNSUPPORTED_FILEID, pair(request.FileId, supportedFileId)));
        }
        if (request.Download ? !file.AcceptsDownload : !file.AcceptsUpload)
            return respond(message, refuse(ERDM_FtcResponseStatus.INVALID_DIRECTION, 0, file));
        if (request.TestMode && (request.Download || !file.Capabilities.HasFlag(ERDM_FtcCapabilities.TESTMODE_SUPPORTED)))
            return respond(message, refuse(ERDM_FtcResponseStatus.UNRESOLVED_ERROR, 0, file));

        var newSession = new Session { Id = request.SessionId, File = file, TestMode = request.TestMode, Download = request.Download };
        if (request.Download)
        {
            if (file.Capabilities.HasFlag(ERDM_FtcCapabilities.DOWNLOAD_KEY)
                && !(file.DownloadKey ?? Array.Empty<byte>()).Concat(new byte[16]).Take(16).SequenceEqual(request.FileData))
                return respond(message, refuse(ERDM_FtcResponseStatus.DOWNLOAD_KEY_REQUIRED, 0, file));
            if (file.Content is null)
                return respond(message, refuse(ERDM_FtcResponseStatus.FILE_NOT_AVAILABLE, 0, file));
            newSession.State = ESessionState.Downloading;
            session = newSession;
            return respond(message, initiateResponse(ERDM_FtcResponseStatus.INITOK_DL, 0, request.SessionId, file.FileId, file, true, (uint)file.Content.Length, 0));
        }

        uint maximumSize = file.MaximumSize != 0 ? file.MaximumSize : DefaultMaximumUploadSize;
        if (request.FileSize == 0 || request.FileSize > maximumSize)
            return respond(message, refuse(ERDM_FtcResponseStatus.FILESIZE_ERROR, maximumSize, file));
        if (file.IsCompatible is not null && !file.IsCompatible(request.FileData, request.FileSize))
            return respond(message, refuse(ERDM_FtcResponseStatus.FILE_NOT_COMPATIBLE, 0, file));
        newSession.State = ESessionState.Uploading;
        newSession.FileSize = request.FileSize;
        newSession.FileCrc = request.FileCrc;
        newSession.Data = new byte[request.FileSize];
        session = newSession;
        return respond(message, initiateResponse(ERDM_FtcResponseStatus.INITOK_UL, 0, request.SessionId, file.FileId, file, false, request.FileSize, 0));
    }

    /// <summary>The session of <paramref name="sessionId"/>, or the status that refuses the request (MODAL_ERROR without a session).</summary>
    private bool trySession(byte sessionId, bool download, out Session s, out ERDM_FtcResponseStatus status, out uint data)
    {
        s = session;
        status = ERDM_FtcResponseStatus.STATUS_OK;
        data = 0;
        if (s is null)
        {
            status = ERDM_FtcResponseStatus.MODAL_ERROR;
            return false;
        }
        if (sessionId != s.Id)
        {
            status = ERDM_FtcResponseStatus.SESSIONID_MISMATCH;
            data = pair(sessionId, s.Id);
            return false;
        }
        if (s.Download != download)
        {
            status = ERDM_FtcResponseStatus.MODAL_ERROR;
            return false;
        }
        s.LastActivity = DateTime.UtcNow;
        return true;
    }

    private RDMMessage setTransferUpload(RDMMessage message)
    {
        if (message.Value is not FtcTransferUploadSetRequest request)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        if (!trySession(request.SessionId, false, out Session s, out var refused, out uint refusedData))
            return respond(message, new FtcTransferUploadResponse((byte)refused, refusedData, session?.NextOffset ?? 0));
        FtcTransferUploadResponse reply(ERDM_FtcResponseStatus status, uint data = 0) => new FtcTransferUploadResponse((byte)status, data, s.NextOffset);

        ushort calculated = FtcCrc.CalculatePacketCrc(message.ParameterData);
        if (calculated != request.PacketCrc && s.File.Capabilities.HasFlag(ERDM_FtcCapabilities.PROCESS_PACKETCRC))
            return respond(message, reply(ERDM_FtcResponseStatus.PACKET_CRC_ERROR, pair(request.PacketCrc, calculated)));
        if (s.State != ESessionState.Uploading)
        {
            // the last packet again (its response was lost): it was taken
            if (request.DataOffset == s.LastOffset && request.Data.Length == s.LastLength && request.PacketCrc == s.LastPacketCrc)
                return respond(message, reply(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
            return respond(message, reply(ERDM_FtcResponseStatus.MODAL_ERROR));
        }
        if (request.DataOffset != s.NextOffset)
        {
            if (request.DataOffset == s.LastOffset && request.Data.Length == s.LastLength && request.PacketCrc == s.LastPacketCrc)
                return respond(message, reply(ERDM_FtcResponseStatus.STATUS_OK));
            return respond(message, reply(ERDM_FtcResponseStatus.OFFSET_ERROR, s.NextOffset));
        }
        if ((ulong)request.DataOffset + (ulong)request.Data.Length > s.FileSize)
            return respond(message, reply(ERDM_FtcResponseStatus.FILESIZE_ERROR, s.FileSize));

        Array.Copy(request.Data, 0, s.Data, request.DataOffset, request.Data.Length);
        s.LastOffset = request.DataOffset;
        s.LastLength = request.Data.Length;
        s.LastPacketCrc = request.PacketCrc;
        s.NextOffset = request.DataOffset + (uint)request.Data.Length;
        if (s.NextOffset < s.FileSize)
            return respond(message, reply(ERDM_FtcResponseStatus.STATUS_OK));

        validate(s);
        return respond(message, reply(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
    }

    /// <summary>The validation of a complete upload (Section 9.3): the FileCRC first, then the check of the file.</summary>
    private static void validate(Session s)
    {
        s.CalculatedFileCrc = FtcCrc.Calculate(s.Data);
        if (s.File.Capabilities.HasFlag(ERDM_FtcCapabilities.PROCESS_FILECRC) && s.CalculatedFileCrc != s.FileCrc)
        {
            s.State = ESessionState.ValidationFailed;
            s.FailedStatus = ERDM_FtcResponseStatus.FILE_CRC_ERROR;
            s.FailedData = pair(s.FileCrc, s.CalculatedFileCrc);
            return;
        }
        bool valid;
        try
        {
            valid = s.File.Validate?.Invoke(s.Data) ?? true;
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"Error validating the upload of file {s.File}");
            valid = false;
        }
        if (!valid)
        {
            s.State = ESessionState.ValidationFailed;
            s.FailedStatus = ERDM_FtcResponseStatus.VALIDATION_ERROR;
            s.FailedData = 0;
            return;
        }
        s.State = ESessionState.Validated;
    }

    private RDMMessage getTransferUpload(RDMMessage message)
    {
        if (message.Value is not byte sessionId)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        if (!trySession(sessionId, false, out Session s, out var refused, out uint refusedData))
            return respond(message, new FtcTransferUploadResponse((byte)refused, refusedData, session?.NextOffset ?? 0));
        var status = s.State == ESessionState.Uploading ? ERDM_FtcResponseStatus.STATUS_OK : ERDM_FtcResponseStatus.TRANSFER_COMPLETE;
        return respond(message, new FtcTransferUploadResponse((byte)status, 0, s.NextOffset));
    }

    private RDMMessage commit(RDMMessage message)
    {
        if (message.Value is not FtcCommitRequest request)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        FtcCommitResponse reply(ERDM_FtcResponseStatus status, uint data = 0, ushort crc = 0)
            => new FtcCommitResponse((byte)status, data, request.TestMode, request.Download, crc, ParentGeneratedDevice.UID);

        if (request.SessionId == SessionIdAll)
            return respond(message, reply(ERDM_FtcResponseStatus.SESSIONID_MISMATCH, pair(request.SessionId, session?.Id ?? 0)));
        Session s = session;
        if (s is not null && request.SessionId == s.Id && s.Download)
            return respond(message, reply(ERDM_FtcResponseStatus.INVALID_DIRECTION));
        if (!trySession(request.SessionId, false, out s, out var refused, out uint refusedData))
            return respond(message, reply(refused, refusedData));
        if (request.TestMode != s.TestMode || request.Download != s.Download || s.State == ESessionState.Uploading)
            return respond(message, reply(ERDM_FtcResponseStatus.MODAL_ERROR));
        if (s.State == ESessionState.ValidationFailed)
            return respond(message, reply(s.FailedStatus, s.FailedData, crcOf(s)));

        var response = reply(ERDM_FtcResponseStatus.STATUS_OK, Timing.CommitTime, crcOf(s));
        if (message.Command == ERDM_Command.SET_COMMAND)
        {
            // the response is sent before the device takes the file; in test mode nothing is kept
            session = null;
            if (!s.TestMode)
            {
                s.File.Content = s.Data;
                var committed = new FtcFileCommittedEventArgs(s.File, s.Data);
                RunSafe(() => Task.Run(() => FileCommitted?.Invoke(this, committed)));
            }
        }
        return respond(message, response);

        static ushort crcOf(Session s) => s.File.Capabilities.HasFlag(ERDM_FtcCapabilities.PROCESS_FILECRC) ? s.CalculatedFileCrc : (ushort)0;
    }

    private RDMMessage cancel(RDMMessage message)
    {
        if (message.Value is not byte sessionId)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        if (sessionId == SessionIdAll)
        {
            session = null;
            return respond(message, new FtcStatusResponse((byte)ERDM_FtcResponseStatus.STATUS_OK, 0));
        }
        if (session is null)
            return respond(message, new FtcStatusResponse((byte)ERDM_FtcResponseStatus.MODAL_ERROR, 0));
        if (session.Id != sessionId)
            return respond(message, new FtcStatusResponse((byte)ERDM_FtcResponseStatus.SESSIONID_MISMATCH, pair(sessionId, session.Id)));
        session = null;
        return respond(message, new FtcStatusResponse((byte)ERDM_FtcResponseStatus.STATUS_OK, 0));
    }

    private RDMMessage transferDownload(RDMMessage message)
    {
        if (message.Value is not FtcTransferDownloadRequest request)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        if (!trySession(request.SessionId, true, out Session s, out var refused, out uint refusedData))
            return respondDownload(message, refused, refusedData, request.SessionId, Array.Empty<byte>(), false);
        bool packetCrc = s.File.Capabilities.HasFlag(ERDM_FtcCapabilities.GENERATE_PACKETCRC);
        byte[] content = s.File.Content ?? Array.Empty<byte>();

        switch (request.DownloadCommand)
        {
            case ERDM_FtcDownloadCommand.GET_NEXT_PACKET:
                if (s.State == ESessionState.DownloadComplete)
                    return respondDownload(message, ERDM_FtcResponseStatus.MODAL_ERROR, 0, s.Id, Array.Empty<byte>(), packetCrc);
                int blockSize = Math.Min(Timing.TransferBlockSize, MaxDownloadBlockSize);
                int length = (int)Math.Min(blockSize, content.Length - s.DownloadPosition);
                s.LastChunkOffset = s.DownloadPosition;
                s.LastChunk = content.Skip((int)s.DownloadPosition).Take(length).ToArray();
                s.DownloadPosition += (uint)length;
                s.LastChunkStatus = s.DownloadPosition >= content.Length ? ERDM_FtcResponseStatus.TRANSFER_COMPLETE : ERDM_FtcResponseStatus.STATUS_OK;
                if (s.LastChunkStatus == ERDM_FtcResponseStatus.TRANSFER_COMPLETE)
                    s.State = ESessionState.DownloadComplete;
                return respondDownload(message, s.LastChunkStatus, 0, s.Id, s.LastChunk, packetCrc);

            case ERDM_FtcDownloadCommand.RESEND_LAST_PACKET:
                if (s.LastChunk is null)
                    return respondDownload(message, ERDM_FtcResponseStatus.MODAL_ERROR, 0, s.Id, Array.Empty<byte>(), packetCrc);
                return respondDownload(message, s.LastChunkStatus, 0, s.Id, s.LastChunk, packetCrc);

            case ERDM_FtcDownloadCommand.GET_FILE_CRC:
                if (!s.File.Capabilities.HasFlag(ERDM_FtcCapabilities.GENERATE_FILECRC))
                    return respondDownload(message, ERDM_FtcResponseStatus.FILE_CRC_NOT_SUPPORTED, 0, s.Id, Array.Empty<byte>(), packetCrc);
                if (s.State != ESessionState.DownloadComplete)
                    return respondDownload(message, ERDM_FtcResponseStatus.MODAL_ERROR, 0, s.Id, Array.Empty<byte>(), packetCrc);
                return respondDownload(message, ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC, FtcCrc.Calculate(content), s.Id, Array.Empty<byte>(), packetCrc);

            default:
                return respondDownload(message, ERDM_FtcResponseStatus.DOWNLOAD_COMMAND_ERROR, (uint)request.DownloadCommand, s.Id, Array.Empty<byte>(), packetCrc);
        }
    }

    private RDMMessage respondDownload(RDMMessage message, ERDM_FtcResponseStatus status, uint data, byte sessionId, byte[] chunk, bool packetCrc)
    {
        var response = new FtcTransferDownloadResponse((byte)status, data, sessionId, chunk, 0);
        if (!packetCrc)
            return respond(message, response);
        // the PacketCRC is over the Parameter Data in front of it
        ushort crc = FtcCrc.CalculatePacketCrc(serialize(message, response));
        return respond(message, new FtcTransferDownloadResponse((byte)status, data, sessionId, chunk, crc));
    }

    private ParameterBag parameterBag(ERDM_Parameter parameter) => new ParameterBag(parameter, ParentGeneratedDevice.UID.ManufacturerID);

    private byte[] serialize(RDMMessage request, object payload)
    {
        var bag = parameterBag(request.Parameter);
        var branch = DataTreeBranch.FromObject(payload, null, bag, request.Command | ERDM_Command.RESPONSE);
        var data = request.Command == ERDM_Command.GET_COMMAND
            ? MetadataFactory.GetResponseMessageData(bag, branch)
            : MetadataFactory.SetResponseMessageData(bag, branch);
        return data.FirstOrDefault() ?? Array.Empty<byte>();
    }

    private RDMMessage respond(RDMMessage request, object payload) => new RDMMessage
    {
        DestUID = request.SourceUID,
        SourceUID = request.DestUID,
        SubDevice = request.SubDevice,
        Parameter = request.Parameter,
        Command = request.Command | ERDM_Command.RESPONSE,
        ParameterData = serialize(request, payload),
    };

    private static RDMMessage nack(RDMMessage request, ERDM_NackReason reason) => new RDMMessage(reason)
    {
        DestUID = request.SourceUID,
        SourceUID = request.DestUID,
        SubDevice = request.SubDevice,
        Parameter = request.Parameter,
        Command = request.Command | ERDM_Command.RESPONSE,
    };
    #endregion

    #region Remote device (controller)
    private EFtcTransferState state = EFtcTransferState.Idle;
    public EFtcTransferState State
    {
        get => state;
        private set
        {
            if (state == value)
                return;
            state = value;
            OnPropertyChanged();
        }
    }
    private long bytesTransferred;
    public long BytesTransferred
    {
        get => Interlocked.Read(ref bytesTransferred);
        private set
        {
            if (Interlocked.Exchange(ref bytesTransferred, value) != value)
                OnPropertyChanged();
        }
    }
    private long totalBytes;
    /// <summary>The size of the file; 0 for a download of a file of unknown size.</summary>
    public long TotalBytes
    {
        get => Interlocked.Read(ref totalBytes);
        private set
        {
            if (Interlocked.Exchange(ref totalBytes, value) != value)
                OnPropertyChanged();
        }
    }
    private ERDM_FtcResponseStatus? lastStatus;
    /// <summary>The last ResponseStatus of the responder.</summary>
    public ERDM_FtcResponseStatus? LastStatus
    {
        get => lastStatus;
        private set
        {
            if (lastStatus == value)
                return;
            lastStatus = value;
            OnPropertyChanged();
        }
    }
    /// <summary>The requirements the responder declared for the current transfer.</summary>
    public FtcInitiateResponse TransferParameters { get; private set; }
    /// <summary>The SessionID of the current transfer, 0 without one.</summary>
    public byte SessionId { get; private set; }
    /// <summary>The UID of the remote device; after a commit the device may come back with another one (<see cref="FtcTransferResult.ExpectedUid"/>).</summary>
    public UID? RemoteUID => ParentRemoteDevice?.UID;

    private readonly SemaphoreSlim transferLock = new SemaphoreSlim(1, 1);
    private static readonly Random random = new Random();
    private static byte newSessionId()
    {
        lock (random)
            return (byte)random.Next(1, 0xFF);
    }

    private void ensureRemote()
    {
        if (ParentRemoteDevice is null)
            throw new InvalidOperationException("A transfer is done by a remote device");
    }

    private async Task<T> request<T>(ERDM_Command command, ERDM_Parameter parameter, object payload, CancellationToken ct, int retries = MaxRetries) where T : class
    {
        for (int attempt = 0; attempt <= retries; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            object response = await ParentRemoteDevice.RequestParameterWithPayload(command, parameter, payload).ConfigureAwait(false);
            if (response is T typed)
            {
                if (typed is FtcInitiateResponse i) LastStatus = i.ResponseStatus;
                else if (typed is FtcTransferUploadResponse u) LastStatus = u.ResponseStatus;
                else if (typed is FtcCommitResponse c) LastStatus = c.ResponseStatus;
                else if (typed is FtcStatusResponse st) LastStatus = st.ResponseStatus;
                else if (typed is FtcTransferDownloadResponse d) LastStatus = d.ResponseStatus;
                return typed;
            }
        }
        return null;
    }

    private static Task delay(uint milliseconds, CancellationToken ct)
        => milliseconds == 0 ? Task.CompletedTask : Task.Delay(TimeSpan.FromMilliseconds(Math.Min(milliseconds, MaxDelayTime)), ct);

    /// <summary>GET:FTC_INITIATE: the requirements of a transfer of <paramref name="fileId"/> (0: the only file), without starting it.</summary>
    public async Task<FtcInitiateResponse> GetTransferParametersAsync(byte fileId = NoFileId, bool download = false, CancellationToken ct = default)
    {
        ensureRemote();
        var response = await request<FtcInitiateResponse>(ERDM_Command.GET_COMMAND, FtcParameters.Initiate,
            new FtcInitiateGetRequest(0, fileId, version.Major, version.Minor, false, download), ct).ConfigureAwait(false);
        if (takeVersionOf(response))
            response = await request<FtcInitiateResponse>(ERDM_Command.GET_COMMAND, FtcParameters.Initiate,
                new FtcInitiateGetRequest(0, fileId, version.Major, version.Minor, false, download), ct).ConfigureAwait(false);
        return response;
    }

    private FtcTransferResult fail(string message, ERDM_FtcResponseStatus? status = null, uint data = 0)
    {
        State = EFtcTransferState.Failed;
        Logger?.LogWarning($"FTC transfer of {ParentRemoteDevice?.UID} failed: {message}");
        return new FtcTransferResult(false, EFtcTransferState.Failed, status, data, message);
    }

    /// <summary>
    /// Uploads <paramref name="file"/> to the file <paramref name="fileId"/> and commits it (with <paramref name="commit"/>; without it stops
    /// validated). In <paramref name="testMode"/> the responder validates the file and keeps nothing. A failed or cancelled upload cancels the
    /// session at the responder.
    /// </summary>
    public async Task<FtcTransferResult> UploadAsync(byte fileId, byte[] file, bool testMode = false, bool commit = true, CancellationToken ct = default)
    {
        ensureRemote();
        if (file is null || file.Length == 0)
            throw new ArgumentException("A file with data", nameof(file));
        await transferLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            BytesTransferred = 0;
            TotalBytes = file.Length;
            LastStatus = null;
            State = EFtcTransferState.Initiating;
            SessionId = newSessionId();
            try
            {
                var result = await upload(fileId, file, testMode, commit, ct).ConfigureAwait(false);
                if (!result.Success)
                    await cancelSession(SessionId).ConfigureAwait(false);
                return result;
            }
            catch (OperationCanceledException)
            {
                await cancelSession(SessionId).ConfigureAwait(false);
                State = EFtcTransferState.Cancelled;
                return new FtcTransferResult(false, EFtcTransferState.Cancelled, Message: "Cancelled");
            }
        }
        finally
        {
            SessionId = 0;
            transferLock.Release();
        }
    }

    private async Task<FtcTransferResult> upload(byte fileId, byte[] file, bool testMode, bool commit, CancellationToken ct)
    {
        // SET:FTC_INITIATE, again after the responder switched to its bootloader
        FtcInitiateResponse initiated = null;
        for (int switches = 0; switches <= MaxRetries; switches++)
        {
            initiated = await initiate(fileId, testMode, false, (uint)file.Length, file.Take(16).ToArray(), FtcCrc.Calculate(file), ct).ConfigureAwait(false);
            if (initiated?.ResponseStatus != ERDM_FtcResponseStatus.SWITCH_TO_BOOTLOADER)
                break;
            State = EFtcTransferState.WaitingInitialDelay;
            await delay(initiated.ResponseData, ct).ConfigureAwait(false);
            State = EFtcTransferState.Initiating;
        }
        if (initiated is null)
            return fail("No response to SET:FTC_INITIATE");
        if (initiated.ResponseStatus == ERDM_FtcResponseStatus.STATUS_OK && initiated.FileId == MultipleFileIds)
            return fail("The device has several files, a FileID has to be chosen", initiated.ResponseStatus);
        if (initiated.ResponseStatus != ERDM_FtcResponseStatus.INITOK_UL)
            return fail($"SET:FTC_INITIATE: {initiated.ResponseStatus}", initiated.ResponseStatus, initiated.ResponseData);
        TransferParameters = initiated;
        OnPropertyChanged(nameof(TransferParameters));

        State = EFtcTransferState.WaitingInitialDelay;
        await delay(initiated.InitialDelayTime, ct).ConfigureAwait(false);
        State = EFtcTransferState.Transferring;

        int blockSize = Math.Clamp((int)initiated.TransferBlockSize, 1, MaxUploadBlockSize);
        uint offset = 0;
        uint accumulated = 0;
        int crcErrors = 0;
        int noProgress = 0;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            byte[] chunk = file.Skip((int)offset).Take(blockSize).ToArray();
            var response = await request<FtcTransferUploadResponse>(ERDM_Command.SET_COMMAND, FtcParameters.TransferUpload,
                uploadPacket(SessionId, offset, chunk), ct).ConfigureAwait(false);
            if (response is null)
                return fail($"No response to SET:FTC_TRANSFER_UPLOAD at offset {offset}");

            uint wait = initiated.InterPacketDelayTime;
            switch (response.ResponseStatus)
            {
                case ERDM_FtcResponseStatus.STATUS_OK:
                case ERDM_FtcResponseStatus.TRANSFER_COMPLETE:
                    crcErrors = 0;
                    uint next = response.DataOffset;
                    if (next <= offset && response.ResponseStatus == ERDM_FtcResponseStatus.STATUS_OK && ++noProgress > MaxRetries)
                        return fail($"The device does not take the packet at offset {offset}", response.ResponseStatus);
                    if (next > offset)
                        noProgress = 0;
                    accumulated += next > offset ? next - offset : 0;
                    offset = next;
                    BytesTransferred = Math.Min(offset, file.Length);
                    if (response.ResponseStatus == ERDM_FtcResponseStatus.TRANSFER_COMPLETE)
                        return await finishUpload(initiated, testMode, commit, ct).ConfigureAwait(false);
                    if (offset >= file.Length)
                        return fail("The device expects more data than the file has", response.ResponseStatus, response.DataOffset);
                    break;

                case ERDM_FtcResponseStatus.STATUS_IN_PROGRESS:
                    // wait as asked, then the responder tells where to continue
                    await delay(response.ResponseData, ct).ConfigureAwait(false);
                    wait = 0;
                    var progress = await pollUpload(ct).ConfigureAwait(false);
                    if (progress is null)
                        return fail("No response to GET:FTC_TRANSFER_UPLOAD");
                    if (progress.ResponseStatus == ERDM_FtcResponseStatus.TRANSFER_COMPLETE)
                    {
                        BytesTransferred = file.Length;
                        return await finishUpload(initiated, testMode, commit, ct).ConfigureAwait(false);
                    }
                    if (progress.ResponseStatus != ERDM_FtcResponseStatus.STATUS_OK)
                        return fail($"GET:FTC_TRANSFER_UPLOAD: {progress.ResponseStatus}", progress.ResponseStatus, progress.ResponseData);
                    offset = progress.DataOffset;
                    BytesTransferred = Math.Min(offset, file.Length);
                    break;

                case ERDM_FtcResponseStatus.PACKET_CRC_ERROR:
                    if (++crcErrors > MaxRetries)
                        return fail($"PacketCRC error at offset {offset}", response.ResponseStatus, response.ResponseData);
                    break;

                case ERDM_FtcResponseStatus.OFFSET_ERROR:
                    if (++noProgress > MaxRetries || response.ResponseData > file.Length)
                        return fail($"Offset error at offset {offset}", response.ResponseStatus, response.ResponseData);
                    offset = response.ResponseData;
                    BytesTransferred = offset;
                    break;

                default:
                    return fail($"SET:FTC_TRANSFER_UPLOAD: {response.ResponseStatus}", response.ResponseStatus, response.ResponseData);
            }

            // the inter packet delay, and the accumulated byte delay after every AccumulatedByteCount bytes
            if (initiated.AccumulatedByteCount != 0 && initiated.AccumulatedByteDelayTime != 0 && accumulated >= initiated.AccumulatedByteCount)
            {
                wait += initiated.AccumulatedByteDelayTime;
                accumulated = 0;
            }
            await delay(wait, ct).ConfigureAwait(false);
        }
    }

    private async Task<FtcTransferUploadResponse> pollUpload(CancellationToken ct)
    {
        for (int polls = 0; polls < 100; polls++)
        {
            var progress = await request<FtcTransferUploadResponse>(ERDM_Command.GET_COMMAND, FtcParameters.TransferUpload, SessionId, ct).ConfigureAwait(false);
            if (progress?.ResponseStatus != ERDM_FtcResponseStatus.STATUS_IN_PROGRESS)
                return progress;
            await delay(Math.Max(1, progress.ResponseData), ct).ConfigureAwait(false);
        }
        return null;
    }

    private async Task<FtcTransferResult> finishUpload(FtcInitiateResponse initiated, bool testMode, bool commit, CancellationToken ct)
    {
        State = EFtcTransferState.Validating;
        await delay(initiated.ValidationDelayTime, ct).ConfigureAwait(false);
        var commitRequest = new FtcCommitRequest(SessionId, testMode, false);

        // GET:FTC_COMMIT until the validation is done
        FtcCommitResponse validated = null;
        for (int polls = 0; polls < 100; polls++)
        {
            validated = await request<FtcCommitResponse>(ERDM_Command.GET_COMMAND, FtcParameters.Commit, commitRequest, ct).ConfigureAwait(false);
            if (validated?.ResponseStatus != ERDM_FtcResponseStatus.STATUS_IN_PROGRESS)
                break;
            await delay(Math.Max(1, validated.ResponseData), ct).ConfigureAwait(false);
        }
        // a device without GET:FTC_COMMIT is committed right after the validation delay
        if (validated is null && !commit)
            return fail("No response to GET:FTC_COMMIT");
        if (validated is not null && validated.ResponseStatus != ERDM_FtcResponseStatus.STATUS_OK)
            return fail($"GET:FTC_COMMIT: {validated.ResponseStatus}", validated.ResponseStatus, validated.ResponseData);
        if (!commit)
        {
            State = EFtcTransferState.Validated;
            return new FtcTransferResult(true, EFtcTransferState.Validated, validated.ResponseStatus, validated.ResponseData,
                CommitTime: validated.ResponseData, ExpectedUid: validated.ExpectedUid, FileCrc: validated.CalculatedFileCrc);
        }

        State = EFtcTransferState.Committing;
        // sent once: without its answer it is unknown whether the device got it, a second commit could make it take the file twice
        var committed = await request<FtcCommitResponse>(ERDM_Command.SET_COMMAND, FtcParameters.Commit, commitRequest, ct, retries: 0).ConfigureAwait(false);
        if (committed is null)
            return fail("No response to SET:FTC_COMMIT: not sent again, the device may take the file already");
        if (committed.ResponseStatus != ERDM_FtcResponseStatus.STATUS_OK)
            return fail($"SET:FTC_COMMIT: {committed.ResponseStatus}", committed.ResponseStatus, committed.ResponseData);
        if (!testMode)
        {
            // the device takes the file, nothing is sent to it meanwhile
            State = EFtcTransferState.WaitingCommitTime;
            try
            {
                await delay(committed.ResponseData, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // the commit is done: no FTC_CANCEL to a device that takes the file, only the waiting stops
            }
        }
        State = EFtcTransferState.Completed;
        return new FtcTransferResult(true, EFtcTransferState.Completed, committed.ResponseStatus, committed.ResponseData,
            CommitTime: committed.ResponseData, ExpectedUid: committed.ExpectedUid, FileCrc: committed.CalculatedFileCrc);
    }

    /// <summary>SET:FTC_TRANSFER_UPLOAD of <paramref name="data"/> at <paramref name="offset"/>, with its PacketCRC.</summary>
    internal static FtcTransferUploadSetRequest uploadPacket(byte sessionId, uint offset, byte[] data)
    {
        var packet = new FtcTransferUploadSetRequest(sessionId, offset, data, 0);
        ushort crc = FtcCrc.CalculatePacketCrc(packet.ToPayloadData());
        return new FtcTransferUploadSetRequest(sessionId, offset, data, crc);
    }

    private async Task<FtcInitiateResponse> initiate(byte fileId, bool testMode, bool download, uint fileSize, byte[] fileData, ushort fileCrc, CancellationToken ct)
    {
        var response = await request<FtcInitiateResponse>(ERDM_Command.SET_COMMAND, FtcParameters.Initiate,
            initiatePacket(SessionId, fileId, version.Major, version.Minor, testMode, download, fileSize, fileData, fileCrc), ct).ConfigureAwait(false);
        // devices built on a draft of the standard (e.g. 0.3) name their version in ResponseData (major << 16 | minor), once more with it
        if (takeVersionOf(response))
            response = await request<FtcInitiateResponse>(ERDM_Command.SET_COMMAND, FtcParameters.Initiate,
                initiatePacket(SessionId, fileId, version.Major, version.Minor, testMode, download, fileSize, fileData, fileCrc), ct).ConfigureAwait(false);
        return response;
    }

    /// <summary>SET:FTC_INITIATE with its PacketCRC.</summary>
    internal static FtcInitiateSetRequest initiatePacket(byte sessionId, byte fileId, byte versionMajor, byte versionMinor, bool testMode, bool download,
        uint fileSize, byte[] fileData, ushort fileCrc)
    {
        var packet = new FtcInitiateSetRequest(sessionId, fileId, versionMajor, versionMinor, testMode, download, fileSize, fileData, fileCrc, 0);
        ushort crc = FtcCrc.CalculatePacketCrc(packet.ToPayloadData());
        return new FtcInitiateSetRequest(sessionId, fileId, versionMajor, versionMinor, testMode, download, fileSize, fileData, fileCrc, crc);
    }

    /// <summary>
    /// Downloads the file <paramref name="fileId"/> (with the <paramref name="downloadKey"/> of a file that needs one). A FileCRC of the
    /// responder is checked; a download with a wrong FileCRC is started again (3 times at most).
    /// </summary>
    public async Task<FtcTransferResult> DownloadAsync(byte fileId, byte[] downloadKey = null, CancellationToken ct = default)
    {
        ensureRemote();
        await transferLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            FtcTransferResult result = null;
            for (int restart = 0; restart <= MaxRetries; restart++)
            {
                BytesTransferred = 0;
                TotalBytes = 0;
                LastStatus = null;
                State = EFtcTransferState.Initiating;
                SessionId = newSessionId();
                try
                {
                    result = await download(fileId, downloadKey, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    await cancelSession(SessionId).ConfigureAwait(false);
                    State = EFtcTransferState.Cancelled;
                    return new FtcTransferResult(false, EFtcTransferState.Cancelled, Message: "Cancelled");
                }
                if (!result.Success)
                    await cancelSession(SessionId).ConfigureAwait(false);
                if (result.Success || result.Status != ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC)
                    return result;
            }
            return result;
        }
        finally
        {
            SessionId = 0;
            transferLock.Release();
        }
    }

    private async Task<FtcTransferResult> download(byte fileId, byte[] downloadKey, CancellationToken ct)
    {
        byte[] key = (downloadKey ?? Array.Empty<byte>()).Concat(new byte[16]).Take(16).ToArray();
        var initiated = await initiate(fileId, false, true, 0, key, 0, ct).ConfigureAwait(false);
        if (initiated is null)
            return fail("No response to SET:FTC_INITIATE");
        if (initiated.ResponseStatus == ERDM_FtcResponseStatus.STATUS_OK && initiated.FileId == MultipleFileIds)
            return fail("The device has several files, a FileID has to be chosen", initiated.ResponseStatus);
        if (initiated.ResponseStatus != ERDM_FtcResponseStatus.INITOK_DL)
            return fail($"SET:FTC_INITIATE: {initiated.ResponseStatus}", initiated.ResponseStatus, initiated.ResponseData);
        TransferParameters = initiated;
        OnPropertyChanged(nameof(TransferParameters));
        TotalBytes = initiated.FileSize;

        State = EFtcTransferState.WaitingInitialDelay;
        await delay(initiated.InitialDelayTime, ct).ConfigureAwait(false);
        State = EFtcTransferState.Transferring;

        bool checkPacketCrc = initiated.Capabilities.HasFlag(ERDM_FtcCapabilities.GENERATE_PACKETCRC);
        var data = new List<byte>();
        var command = ERDM_FtcDownloadCommand.GET_NEXT_PACKET;
        int resends = 0;
        int inProgress = 0;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            var response = await requestOnce<FtcTransferDownloadResponse>(FtcParameters.TransferDownload,
                new FtcTransferDownloadRequest(SessionId, (byte)command, 0)).ConfigureAwait(false);
            bool valid = response is not null && (!checkPacketCrc || response.PacketCrc == packetCrcOf(response));
            if (!valid)
            {
                // the next packet is the one the responder already sent: ask for it again
                if (++resends > MaxRetries)
                    return fail(response is null ? "No response to GET:FTC_TRANSFER_DOWNLOAD" : $"PacketCRC error at offset {data.Count}");
                command = ERDM_FtcDownloadCommand.RESEND_LAST_PACKET;
                continue;
            }
            switch (response.ResponseStatus)
            {
                case ERDM_FtcResponseStatus.STATUS_OK:
                case ERDM_FtcResponseStatus.TRANSFER_COMPLETE:
                    resends = 0;
                    inProgress = 0;
                    data.AddRange(response.Data);
                    BytesTransferred = data.Count;
                    command = ERDM_FtcDownloadCommand.GET_NEXT_PACKET;
                    if (response.ResponseStatus == ERDM_FtcResponseStatus.TRANSFER_COMPLETE)
                        return await finishDownload(initiated, data.ToArray(), ct).ConfigureAwait(false);
                    await delay(initiated.InterPacketDelayTime, ct).ConfigureAwait(false);
                    break;

                case ERDM_FtcResponseStatus.STATUS_IN_PROGRESS:
                    if (++inProgress > 100)
                        return fail("The device stays in progress", response.ResponseStatus, response.ResponseData);
                    await delay(Math.Max(1, response.ResponseData), ct).ConfigureAwait(false);
                    break;

                default:
                    return fail($"GET:FTC_TRANSFER_DOWNLOAD: {response.ResponseStatus}", response.ResponseStatus, response.ResponseData);
            }
        }
    }

    /// <summary>One request without retries (a download asks with RESEND_LAST_PACKET instead).</summary>
    private async Task<T> requestOnce<T>(ERDM_Parameter parameter, object payload) where T : class
    {
        var response = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, parameter, payload).ConfigureAwait(false) as T;
        if (response is FtcTransferDownloadResponse d)
            LastStatus = d.ResponseStatus;
        return response;
    }

    private static ushort packetCrcOf(FtcTransferDownloadResponse response)
        => FtcCrc.CalculatePacketCrc(response.ToPayloadData());

    private async Task<FtcTransferResult> finishDownload(FtcInitiateResponse initiated, byte[] data, CancellationToken ct)
    {
        TotalBytes = data.Length;
        if (!initiated.Capabilities.HasFlag(ERDM_FtcCapabilities.GENERATE_FILECRC))
        {
            State = EFtcTransferState.Completed;
            return new FtcTransferResult(true, EFtcTransferState.Completed, ERDM_FtcResponseStatus.TRANSFER_COMPLETE, Data: data);
        }
        State = EFtcTransferState.CheckingFileCrc;
        await delay(initiated.ValidationDelayTime, ct).ConfigureAwait(false);
        FtcTransferDownloadResponse crcResponse = null;
        for (int polls = 0; polls < 100; polls++)
        {
            crcResponse = await request<FtcTransferDownloadResponse>(ERDM_Command.GET_COMMAND, FtcParameters.TransferDownload,
                new FtcTransferDownloadRequest(SessionId, (byte)ERDM_FtcDownloadCommand.GET_FILE_CRC, 0), ct).ConfigureAwait(false);
            if (crcResponse?.ResponseStatus != ERDM_FtcResponseStatus.STATUS_IN_PROGRESS)
                break;
            await delay(Math.Max(1, crcResponse.ResponseData), ct).ConfigureAwait(false);
        }
        if (crcResponse is null)
            return fail("No response to GET:FTC_TRANSFER_DOWNLOAD (FileCRC)");
        if (crcResponse.ResponseStatus == ERDM_FtcResponseStatus.FILE_CRC_NOT_SUPPORTED)
        {
            State = EFtcTransferState.Completed;
            return new FtcTransferResult(true, EFtcTransferState.Completed, crcResponse.ResponseStatus, Data: data);
        }
        if (crcResponse.ResponseStatus != ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC)
            return fail($"GET:FTC_TRANSFER_DOWNLOAD (FileCRC): {crcResponse.ResponseStatus}", crcResponse.ResponseStatus, crcResponse.ResponseData);
        ushort expected = (ushort)crcResponse.ResponseData;
        ushort calculated = FtcCrc.Calculate(data);
        if (expected != calculated)
            return fail($"FileCRC {calculated:X4} of the download, the device has {expected:X4}", ERDM_FtcResponseStatus.DOWNLOAD_FILE_CRC, crcResponse.ResponseData);
        State = EFtcTransferState.Completed;
        return new FtcTransferResult(true, EFtcTransferState.Completed, crcResponse.ResponseStatus, crcResponse.ResponseData, Data: data, FileCrc: calculated);
    }

    /// <summary>SET:FTC_CANCEL of the current transfer, or of every session at the responder (<see cref="SessionIdAll"/>).</summary>
    public async Task<bool> CancelAsync(byte sessionId = SessionIdAll)
    {
        ensureRemote();
        return await cancelSession(sessionId).ConfigureAwait(false);
    }

    private async Task<bool> cancelSession(byte sessionId)
    {
        if (sessionId == 0)
            return false;
        try
        {
            var response = await request<FtcStatusResponse>(ERDM_Command.SET_COMMAND, FtcParameters.Cancel, sessionId, CancellationToken.None).ConfigureAwait(false);
            // nothing to cancel is no error
            return response?.ResponseStatus is ERDM_FtcResponseStatus.STATUS_OK or ERDM_FtcResponseStatus.MODAL_ERROR or ERDM_FtcResponseStatus.SESSIONID_MISMATCH;
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, $"FTC_CANCEL of session {sessionId} of {ParentRemoteDevice?.UID}");
            return false;
        }
    }
    #endregion

    protected override void OnDispose()
    {
        FileCommitted = null;
        failsafeTimer?.Dispose();
        failsafeTimer = null;
    }
}

/// <summary>An upload a generated device took by SET:FTC_COMMIT.</summary>
public sealed class FtcFileCommittedEventArgs : EventArgs
{
    public FtcFile File { get; }
    public byte[] Data { get; }
    public FtcFileCommittedEventArgs(FtcFile file, byte[] data)
    {
        File = file;
        Data = data;
    }
}
