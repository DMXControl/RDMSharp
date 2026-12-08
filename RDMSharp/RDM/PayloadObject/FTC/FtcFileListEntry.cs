using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>A file of FTC_FILELIST (E1.37-4): its FileID, what can be done with it, a description and the suffix (without the dot).</summary>
[DataTreeObject(ERDM_Parameter.FTC_FILELIST, Command.ECommandDublicate.GetResponse, true, "files")]
public class FtcFileListEntry : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcFileListEntry(
        [DataTreeObjectParameter("file_id")] byte fileId,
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
        [DataTreeObjectParameter("file_description")] string description,
        [DataTreeObjectParameter("file_suffix")] string suffix)
    {
        FileId = fileId;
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
        Description = trimText(description);
        Suffix = trimText(suffix);
    }

    public FtcFileListEntry(byte fileId, ERDM_FtcCapabilities capabilities, string description, string suffix)
    {
        FileId = fileId;
        Capabilities = capabilities;
        Description = trimText(description);
        Suffix = trimText(suffix);
    }

    [DataTreeObjectProperty("file_id", 0)]
    public byte FileId { get; private set; }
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
    [DataTreeObjectProperty("file_description", 2)]
    public string Description { get; private set; }
    [DataTreeObjectProperty("file_suffix", 3)]
    public string Suffix { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(FileId));
        data.AddRange(Tools.ValueToData((uint)Capabilities));
        data.AddRange(fixedLength(System.Text.Encoding.ASCII.GetBytes(Description ?? string.Empty), 32));
        data.AddRange(fixedLength(System.Text.Encoding.ASCII.GetBytes(Suffix ?? string.Empty), 6));
        return data.ToArray();
    }

    /// <summary>A fixed text field: up to the first NUL, without trailing spaces.</summary>
    private static string trimText(string text) => text?.Split('\0')[0].TrimEnd() ?? string.Empty;

    /// <summary>The data cut or padded with zeros to <paramref name="length"/>.</summary>
    private static byte[] fixedLength(byte[] data, int length)
    {
        byte[] result = new byte[length];
        Array.Copy(data ?? Array.Empty<byte>(), result, Math.Min(length, data?.Length ?? 0));
        return result;
    }
}
