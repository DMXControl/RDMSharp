using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

/// <summary>SET:FTC_INITIATE (E1.37-4): starts a transfer. For an upload FileData holds the first 16 bytes of the file, for a download the download key (or zeros).</summary>
[DataTreeObject(ERDM_Parameter.FTC_INITIATE, Command.ECommandDublicate.SetRequest)]
public class FtcInitiateSetRequest : AbstractRDMPayloadObject
{
    [DataTreeObjectConstructor]
    public FtcInitiateSetRequest(
        [DataTreeObjectParameter("session_id")] byte sessionId,
        [DataTreeObjectParameter("file_id")] byte fileId,
        [DataTreeObjectParameter("ftc_version_major")] byte versionMajor,
        [DataTreeObjectParameter("ftc_version_minor")] byte versionMinor,
        [DataTreeObjectParameter("transfer_flags/test_mode")] bool testMode,
        [DataTreeObjectParameter("transfer_flags/download")] bool download,
        [DataTreeObjectParameter("file_size")] uint fileSize,
        [DataTreeObjectParameter("file_data")] byte[] fileData,
        [DataTreeObjectParameter("file_crc")] ushort fileCrc,
        [DataTreeObjectParameter("packet_crc")] ushort packetCrc)
    {
        SessionId = sessionId;
        FileId = fileId;
        VersionMajor = versionMajor;
        VersionMinor = versionMinor;
        TestMode = testMode;
        Download = download;
        FileSize = fileSize;
        FileData = fixedLength(fileData, 16);
        FileCrc = fileCrc;
        PacketCrc = packetCrc;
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
    [DataTreeObjectProperty("file_size", 5)]
    public uint FileSize { get; private set; }
    [DataTreeObjectProperty("file_data", 6)]
    public byte[] FileData { get; private set; }
    [DataTreeObjectProperty("file_crc", 7)]
    public ushort FileCrc { get; private set; }
    [DataTreeObjectProperty("packet_crc", 8)]
    public ushort PacketCrc { get; private set; }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(SessionId));
        data.AddRange(Tools.ValueToData(FileId));
        data.AddRange(Tools.ValueToData(VersionMajor));
        data.AddRange(Tools.ValueToData(VersionMinor));
        data.AddRange(Tools.ValueToData((ushort)((TestMode ? 1 : 0) | (Download ? 2 : 0))));
        data.AddRange(Tools.ValueToData(FileSize));
        data.AddRange(fixedLength(FileData, 16));
        data.AddRange(Tools.ValueToData(FileCrc));
        data.AddRange(Tools.ValueToData(PacketCrc));
        return data.ToArray();
    }

    /// <summary>The data cut or padded with zeros to <paramref name="length"/>.</summary>
    private static byte[] fixedLength(byte[] data, int length)
    {
        byte[] result = new byte[length];
        Array.Copy(data ?? Array.Empty<byte>(), result, Math.Min(length, data?.Length ?? 0));
        return result;
    }
}
