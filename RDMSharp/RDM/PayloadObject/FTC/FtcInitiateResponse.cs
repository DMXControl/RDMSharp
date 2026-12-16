using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>The response to GET/SET:FTC_INITIATE (E1.37-4): the status, the session and the requirements of the transfer (block size, delays in ms).</summary>
[DataTreeObject(ERDM_Parameter.FTC_INITIATE, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.FTC_INITIATE, Command.ECommandDublicate.SetResponse)]
public class FtcInitiateResponse : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcInitiateResponse(
        [DataTreeObjectParameter("response_status")] byte responseStatus,
        [DataTreeObjectParameter("response_data")] uint responseData,
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("file_id")] byte fileId,
        [DataTreeObjectParameter("ftc_version_major")] byte versionMajor,
        [DataTreeObjectParameter("ftc_version_minor")] byte versionMinor,
        [DataTreeObjectParameter("file_size")] uint fileSize,
        [DataTreeObjectParameter("capabilities/accept_upload")] bool acceptUpload,
        [DataTreeObjectParameter("capabilities/accept_download")] bool acceptDownload,
        [DataTreeObjectParameter("capabilities/process_filecrc")] bool processFileCrc,
        [DataTreeObjectParameter("capabilities/process_packetcrc")] bool processPacketCrc,
        [DataTreeObjectParameter("capabilities/generate_filecrc")] bool generateFileCrc,
        [DataTreeObjectParameter("capabilities/generate_packetcrc")] bool generatePacketCrc,
        [DataTreeObjectParameter("capabilities/download_key")] bool downloadKey,
        [DataTreeObjectParameter("capabilities/bootloader_switch")] bool bootloaderSwitch,
        [DataTreeObjectParameter("capabilities/nsc_no_interleave")] bool nscNoInterleave,
        [DataTreeObjectParameter("capabilities/nsc_ignore")] bool nscIgnore,
        [DataTreeObjectParameter("capabilities/functional_limit")] bool functionalLimit,
        [DataTreeObjectParameter("capabilities/e137_lock")] bool e137Lock,
        [DataTreeObjectParameter("capabilities/other_lock")] bool otherLock,
        [DataTreeObjectParameter("capabilities/accept_broadcasts")] bool acceptBroadcasts,
        [DataTreeObjectParameter("capabilities/fail_may_brick")] bool failMayBrick,
        [DataTreeObjectParameter("capabilities/alternate_error_recovery")] bool alternateErrorRecovery,
        [DataTreeObjectParameter("capabilities/testmode_supported")] bool testModeSupported,
        [DataTreeObjectParameter("data_offset")] uint dataOffset,
        [DataTreeObjectParameter("transfer_block_size")] byte transferBlockSize,
        [DataTreeObjectParameter("initial_delay_time")] double initialDelayTimeSeconds,
        [DataTreeObjectParameter("inter_packet_delay_time")] double interPacketDelayTimeSeconds,
        [DataTreeObjectParameter("accumulated_byte_count")] uint accumulatedByteCount,
        [DataTreeObjectParameter("accumulated_byte_delay_time")] double accumulatedByteDelayTimeSeconds,
        [DataTreeObjectParameter("validation_delay_time")] double validationDelayTimeSeconds,
        [DataTreeObjectParameter("max_inter_packet_delay_time")] double maxInterPacketDelayTimeSeconds)
    {
        ResponseStatus = (ERDM_FtcResponseStatus)responseStatus;
        ResponseData = responseData;
        SessionId = sessionId;
        FileId = fileId;
        VersionMajor = versionMajor;
        VersionMinor = versionMinor;
        FileSize = fileSize;
        Capabilities = (acceptUpload ? ERDM_FtcCapabilities.ACCEPT_UPLOAD : 0)
            | (acceptDownload ? ERDM_FtcCapabilities.ACCEPT_DOWNLOAD : 0)
            | (processFileCrc ? ERDM_FtcCapabilities.PROCESS_FILECRC : 0)
            | (processPacketCrc ? ERDM_FtcCapabilities.PROCESS_PACKETCRC : 0)
            | (generateFileCrc ? ERDM_FtcCapabilities.GENERATE_FILECRC : 0)
            | (generatePacketCrc ? ERDM_FtcCapabilities.GENERATE_PACKETCRC : 0)
            | (downloadKey ? ERDM_FtcCapabilities.DOWNLOAD_KEY : 0)
            | (bootloaderSwitch ? ERDM_FtcCapabilities.BOOTLOADER_SWITCH : 0)
            | (nscNoInterleave ? ERDM_FtcCapabilities.NSC_NO_INTERLEAVE : 0)
            | (nscIgnore ? ERDM_FtcCapabilities.NSC_IGNORE : 0)
            | (functionalLimit ? ERDM_FtcCapabilities.FUNCTIONAL_LIMIT : 0)
            | (e137Lock ? ERDM_FtcCapabilities.E137_LOCK : 0)
            | (otherLock ? ERDM_FtcCapabilities.OTHER_LOCK : 0)
            | (acceptBroadcasts ? ERDM_FtcCapabilities.ACCEPT_BROADCASTS : 0)
            | (failMayBrick ? ERDM_FtcCapabilities.FAIL_MAY_BRICK : 0)
            | (alternateErrorRecovery ? ERDM_FtcCapabilities.ALTERNATE_ERROR_RECOVERY : 0)
            | (testModeSupported ? ERDM_FtcCapabilities.TESTMODE_SUPPORTED : 0);
        DataOffset = dataOffset;
        TransferBlockSize = transferBlockSize;
        InitialDelayTime = (uint)Math.Round(initialDelayTimeSeconds * 1000);
        InterPacketDelayTime = (ushort)Math.Round(interPacketDelayTimeSeconds * 1000);
        AccumulatedByteCount = accumulatedByteCount;
        AccumulatedByteDelayTime = (ushort)Math.Round(accumulatedByteDelayTimeSeconds * 1000);
        ValidationDelayTime = (ushort)Math.Round(validationDelayTimeSeconds * 1000);
        MaxInterPacketDelayTime = (ushort)Math.Round(maxInterPacketDelayTimeSeconds * 1000);
    }

    public FtcInitiateResponse(ERDM_FtcResponseStatus responseStatus, uint responseData, byte sessionId, byte fileId, byte versionMajor, byte versionMinor, uint fileSize, ERDM_FtcCapabilities capabilities, uint dataOffset, byte transferBlockSize, uint initialDelayTime, ushort interPacketDelayTime, uint accumulatedByteCount, ushort accumulatedByteDelayTime, ushort validationDelayTime, ushort maxInterPacketDelayTime)
    {
        ResponseStatus = responseStatus;
        ResponseData = responseData;
        SessionId = sessionId;
        FileId = fileId;
        VersionMajor = versionMajor;
        VersionMinor = versionMinor;
        FileSize = fileSize;
        Capabilities = capabilities;
        DataOffset = dataOffset;
        TransferBlockSize = transferBlockSize;
        InitialDelayTime = initialDelayTime;
        InterPacketDelayTime = interPacketDelayTime;
        AccumulatedByteCount = accumulatedByteCount;
        AccumulatedByteDelayTime = accumulatedByteDelayTime;
        ValidationDelayTime = validationDelayTime;
        MaxInterPacketDelayTime = maxInterPacketDelayTime;
    }

    [DataTreeObjectProperty("response_status", 0)]
    public ERDM_FtcResponseStatus ResponseStatus { get; private set; }
    [DataTreeObjectProperty("response_data", 1)]
    public uint ResponseData { get; private set; }
    [DataTreeObjectProperty("session_id", 2)]
    public byte SessionId { get; private set; }
    [DataTreeObjectProperty("file_id", 3)]
    public byte FileId { get; private set; }
    [DataTreeObjectProperty("ftc_version_major", 4)]
    public byte VersionMajor { get; private set; }
    [DataTreeObjectProperty("ftc_version_minor", 5)]
    public byte VersionMinor { get; private set; }
    [DataTreeObjectProperty("file_size", 6)]
    public uint FileSize { get; private set; }
    public ERDM_FtcCapabilities Capabilities { get; private set; }
    [DataTreeObjectProperty("capabilities/accept_upload", 0)]
    public bool AcceptUpload => Capabilities.HasFlag(ERDM_FtcCapabilities.ACCEPT_UPLOAD);
    [DataTreeObjectProperty("capabilities/accept_download", 1)]
    public bool AcceptDownload => Capabilities.HasFlag(ERDM_FtcCapabilities.ACCEPT_DOWNLOAD);
    [DataTreeObjectProperty("capabilities/process_filecrc", 2)]
    public bool ProcessFileCrc => Capabilities.HasFlag(ERDM_FtcCapabilities.PROCESS_FILECRC);
    [DataTreeObjectProperty("capabilities/process_packetcrc", 3)]
    public bool ProcessPacketCrc => Capabilities.HasFlag(ERDM_FtcCapabilities.PROCESS_PACKETCRC);
    [DataTreeObjectProperty("capabilities/generate_filecrc", 4)]
    public bool GenerateFileCrc => Capabilities.HasFlag(ERDM_FtcCapabilities.GENERATE_FILECRC);
    [DataTreeObjectProperty("capabilities/generate_packetcrc", 5)]
    public bool GeneratePacketCrc => Capabilities.HasFlag(ERDM_FtcCapabilities.GENERATE_PACKETCRC);
    [DataTreeObjectProperty("capabilities/download_key", 6)]
    public bool DownloadKey => Capabilities.HasFlag(ERDM_FtcCapabilities.DOWNLOAD_KEY);
    [DataTreeObjectProperty("capabilities/bootloader_switch", 7)]
    public bool BootloaderSwitch => Capabilities.HasFlag(ERDM_FtcCapabilities.BOOTLOADER_SWITCH);
    [DataTreeObjectProperty("capabilities/nsc_no_interleave", 8)]
    public bool NscNoInterleave => Capabilities.HasFlag(ERDM_FtcCapabilities.NSC_NO_INTERLEAVE);
    [DataTreeObjectProperty("capabilities/nsc_ignore", 9)]
    public bool NscIgnore => Capabilities.HasFlag(ERDM_FtcCapabilities.NSC_IGNORE);
    [DataTreeObjectProperty("capabilities/functional_limit", 10)]
    public bool FunctionalLimit => Capabilities.HasFlag(ERDM_FtcCapabilities.FUNCTIONAL_LIMIT);
    [DataTreeObjectProperty("capabilities/e137_lock", 11)]
    public bool E137Lock => Capabilities.HasFlag(ERDM_FtcCapabilities.E137_LOCK);
    [DataTreeObjectProperty("capabilities/other_lock", 12)]
    public bool OtherLock => Capabilities.HasFlag(ERDM_FtcCapabilities.OTHER_LOCK);
    [DataTreeObjectProperty("capabilities/accept_broadcasts", 13)]
    public bool AcceptBroadcasts => Capabilities.HasFlag(ERDM_FtcCapabilities.ACCEPT_BROADCASTS);
    [DataTreeObjectProperty("capabilities/fail_may_brick", 14)]
    public bool FailMayBrick => Capabilities.HasFlag(ERDM_FtcCapabilities.FAIL_MAY_BRICK);
    [DataTreeObjectProperty("capabilities/alternate_error_recovery", 15)]
    public bool AlternateErrorRecovery => Capabilities.HasFlag(ERDM_FtcCapabilities.ALTERNATE_ERROR_RECOVERY);
    [DataTreeObjectProperty("capabilities/testmode_supported", 16)]
    public bool TestModeSupported => Capabilities.HasFlag(ERDM_FtcCapabilities.TESTMODE_SUPPORTED);
    [DataTreeObjectProperty("data_offset", 8)]
    public uint DataOffset { get; private set; }
    [DataTreeObjectProperty("transfer_block_size", 9)]
    public byte TransferBlockSize { get; private set; }
    /// <summary>In ms.</summary>
    public uint InitialDelayTime { get; private set; }
    [DataTreeObjectProperty("initial_delay_time", 10)]
    public double InitialDelayTimeSeconds => InitialDelayTime / 1000.0;
    /// <summary>In ms.</summary>
    public ushort InterPacketDelayTime { get; private set; }
    [DataTreeObjectProperty("inter_packet_delay_time", 11)]
    public double InterPacketDelayTimeSeconds => InterPacketDelayTime / 1000.0;
    [DataTreeObjectProperty("accumulated_byte_count", 12)]
    public uint AccumulatedByteCount { get; private set; }
    /// <summary>In ms.</summary>
    public ushort AccumulatedByteDelayTime { get; private set; }
    [DataTreeObjectProperty("accumulated_byte_delay_time", 13)]
    public double AccumulatedByteDelayTimeSeconds => AccumulatedByteDelayTime / 1000.0;
    /// <summary>In ms.</summary>
    public ushort ValidationDelayTime { get; private set; }
    [DataTreeObjectProperty("validation_delay_time", 14)]
    public double ValidationDelayTimeSeconds => ValidationDelayTime / 1000.0;
    /// <summary>In ms.</summary>
    public ushort MaxInterPacketDelayTime { get; private set; }
    [DataTreeObjectProperty("max_inter_packet_delay_time", 15)]
    public double MaxInterPacketDelayTimeSeconds => MaxInterPacketDelayTime / 1000.0;

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData((byte)ResponseStatus));
        data.AddRange(Tools.ValueToData(ResponseData));
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Tools.ValueToData(FileId));
        data.AddRange(Tools.ValueToData(VersionMajor));
        data.AddRange(Tools.ValueToData(VersionMinor));
        data.AddRange(Tools.ValueToData(FileSize));
        data.AddRange(Tools.ValueToData((uint)Capabilities));
        data.AddRange(Tools.ValueToData(DataOffset));
        data.AddRange(Tools.ValueToData(TransferBlockSize));
        data.AddRange(Tools.ValueToData(InitialDelayTime));
        data.AddRange(Tools.ValueToData(InterPacketDelayTime));
        data.AddRange(Tools.ValueToData(AccumulatedByteCount));
        data.AddRange(Tools.ValueToData(AccumulatedByteDelayTime));
        data.AddRange(Tools.ValueToData(ValidationDelayTime));
        data.AddRange(Tools.ValueToData(MaxInterPacketDelayTime));
        return data.ToArray();
    }
}
