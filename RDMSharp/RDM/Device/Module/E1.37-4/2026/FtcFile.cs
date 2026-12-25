using System;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A file a generated device offers by File Transfer Control (E1.37-4): what can be done with it (<see cref="Capabilities"/>), the content
/// a controller can download and the checks of an upload. An upload taken by SET:FTC_COMMIT (not in test mode) becomes the content.
/// </summary>
public sealed class FtcFile
{
    public byte FileId { get; }
    public ERDM_FtcCapabilities Capabilities { get; }
    public string Description { get; }
    /// <summary>The suffix of the file without the dot (up to 6 characters).</summary>
    public string Suffix { get; }
    /// <summary>The largest file an upload may have, 0 if unknown (no limit).</summary>
    public uint MaximumSize { get; }
    /// <summary>The file a download gets; <c>null</c> if there is none (FILE_NOT_AVAILABLE).</summary>
    public byte[] Content { get; set; }
    /// <summary>The download key (16 bytes) a download has to offer if <see cref="ERDM_FtcCapabilities.DOWNLOAD_KEY"/> is set.</summary>
    public byte[] DownloadKey { get; init; }
    /// <summary>Whether an upload fits the device, judged from its first 16 bytes and its size (SET:FTC_INITIATE); <c>null</c>: every file.</summary>
    public Func<byte[], uint, bool> IsCompatible { get; init; }
    /// <summary>The validation of a complete upload; <c>null</c>: every file is valid.</summary>
    public Func<byte[], bool> Validate { get; init; }

    public FtcFile(byte fileId, ERDM_FtcCapabilities capabilities, string description, string suffix, uint maximumSize = 0, byte[] content = null)
    {
        if (fileId == 0 || fileId == 0xFF)
            throw new ArgumentOutOfRangeException(nameof(fileId), "A FileID is 1 to 254");
        FileId = fileId;
        Capabilities = capabilities;
        Description = description ?? string.Empty;
        Suffix = suffix ?? string.Empty;
        MaximumSize = maximumSize;
        Content = content;
    }

    public bool AcceptsUpload => Capabilities.HasFlag(ERDM_FtcCapabilities.ACCEPT_UPLOAD);
    public bool AcceptsDownload => Capabilities.HasFlag(ERDM_FtcCapabilities.ACCEPT_DOWNLOAD);

    public override string ToString() => $"{FileId}: {Description} (.{Suffix})";
}

/// <summary>
/// The requirements of a transfer a generated device declares in its FTC_INITIATE responses (E1.37-4, Section 8.6), the times in ms.
/// </summary>
public sealed record FtcTiming
{
    /// <summary>The bytes of file data per packet: 1 to 224 (a download uses at most 223).</summary>
    public byte TransferBlockSize { get; init; } = 224;
    public uint InitialDelayTime { get; init; }
    public ushort InterPacketDelayTime { get; init; }
    public uint AccumulatedByteCount { get; init; }
    public ushort AccumulatedByteDelayTime { get; init; }
    public ushort ValidationDelayTime { get; init; }
    public ushort MaxInterPacketDelayTime { get; init; }
    /// <summary>The time the device is offline after SET:FTC_COMMIT.</summary>
    public uint CommitTime { get; init; }
}
