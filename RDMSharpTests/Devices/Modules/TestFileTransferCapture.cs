using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The File Transfer Control messages of a captured firmware update of a fixture (FTC version 0.3, a draft of E1.37-4),
/// parsed as they were on the wire. This is how this one device does it, not a reference of the standard: where it differs
/// (the bytes after the file list, no GET:FTC_COMMIT) it is tolerated, the module itself follows the standard. The raw bytes are the point here: the payloads have to be read as a real device sends them,
/// e.g. the file list with 34 bytes the device appends after its two entries.
/// The update: one session, 1685 packets of 224 bytes and a last one of 72 bytes (377512 bytes in all), INITOK_UL, TRANSFER_COMPLETE
/// with the last packet, then SET:FTC_COMMIT right after the validation delay (no GET:FTC_COMMIT), commit time 45 s.
/// </summary>
public class TestFileTransferCapture
{
    private static readonly UID DEVICE_UID = new UID(0x08A4, 0x013305A5);

    private static readonly byte[] FILELIST = Convert.FromHexString(
        "010000000D4649524D5741524500000000000000000000000000000000000000000000000042494E0000000200000032" +
        "4C4F4746494C450000000000000000000000000000000000000000000000000042494E00000001010101010101010101" +
        "010101010101010101010101010101010101010101010101");
    private static readonly byte[] INITIATE_REQUEST = Convert.FromHexString(
        "0101000300000005C2A82A2A2A2A2A2A202A2A2A2A2A2A2A2066C95D1FB6");
    private static readonly byte[] INITIATE_RESPONSE = Convert.FromHexString(
        "0100000000010100030005C2A80000000D00000000E00000012C003C000000000000012C012C");
    private static readonly byte[] FIRST_PACKET = Convert.FromHexString(
        "01000000002A2A2A2A2A2A202A2A2A2A2A2A2A206669726D7761726520757067726164652066696C65000AED00000100" +
        "84AF04000002026269DE8950CB0020454100084D4100084F410008514100085341000855410008000000000000000000" +
        "000000000000005741000859410008000000005B410008AF4300085F4100085F4100085F4100085F4100085F4100085F" +
        "4100085F4100085F4100085F410008914300085F4100085F4100085F4100085F4100085F4100085F4100085F4100085F" +
        "4100085F4100085F4100085F4100085F4100085F410008DFFE02085F4100085F4100085F4193D2");
    private static readonly byte[] FIRST_PACKET_RESPONSE = Convert.FromHexString(
        "0000000000000000E0");
    private static readonly byte[] LAST_PACKET = Convert.FromHexString(
        "010005C2600411290511290611090711290011290111290211290311491C11291D11291E11291F11291811291911491A" +
        "11491B1129141129151149161129171129101129111129121132131313EE1D");
    private static readonly byte[] LAST_PACKET_RESPONSE = Convert.FromHexString(
        "04000000000005C2A8");
    private static readonly byte[] COMMIT_REQUEST = Convert.FromHexString(
        "010000");
    private static readonly byte[] COMMIT_RESPONSE = Convert.FromHexString(
        "000000AFC80000C95D08A4013305A5");

    private const uint FILE_SIZE = 0x0005C2A8;

    [Test]
    public void TestFileList_TrailingBytesOfTheDevice()
    {
        // as it is the payload does not fit the define and is not interpreted
        Assert.That(parse(ERDM_Command.GET_COMMAND_RESPONSE, ERDM_Parameter.FTC_FILELIST, FILELIST), Is.Null);

        // the complete entries are taken (what a remote device does with this response)
        var define = MetadataFactory.GetDefine(new ParameterBag(ERDM_Parameter.FTC_FILELIST));
        Assert.That(MetadataFactory.TryRepairPayload(define, RDMSharp.Metadata.JSON.Command.ECommandDublicate.GetResponse, Array.Empty<byte>(), FILELIST, out byte[] repaired, out string note), Is.True);
        Assert.That(repaired, Is.EqualTo(FILELIST.Take(2 * 43).ToArray()));
        Assert.That(note, Does.Contain("34 bytes"));
        var value = parse(ERDM_Command.GET_COMMAND_RESPONSE, ERDM_Parameter.FTC_FILELIST, repaired);
        Assert.That(value, Is.InstanceOf<FtcFileListEntry[]>());
        var files = (FtcFileListEntry[])value!;
        Assert.That(files, Has.Length.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(files[0].FileId, Is.EqualTo(1));
            Assert.That(files[0].Description, Is.EqualTo("FIRMWARE"));
            Assert.That(files[0].Suffix, Is.EqualTo("BIN"));
            Assert.That(files[0].Capabilities, Is.EqualTo(ERDM_FtcCapabilities.ACCEPT_UPLOAD | ERDM_FtcCapabilities.PROCESS_FILECRC | ERDM_FtcCapabilities.PROCESS_PACKETCRC));

            Assert.That(files[1].FileId, Is.EqualTo(2));
            Assert.That(files[1].Description, Is.EqualTo("LOGFILE"));
            Assert.That(files[1].Suffix, Is.EqualTo("BIN"));
            Assert.That(files[1].Capabilities, Is.EqualTo(ERDM_FtcCapabilities.ACCEPT_DOWNLOAD | ERDM_FtcCapabilities.GENERATE_FILECRC | ERDM_FtcCapabilities.GENERATE_PACKETCRC));
        }
    }

    [Test]
    public void TestInitiate_Request()
    {
        var request = parse(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE, INITIATE_REQUEST) as FtcInitiateSetRequest;
        Assert.That(request, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(request!.SessionId, Is.EqualTo(1));
            Assert.That(request.FileId, Is.EqualTo(1));
            Assert.That(request.VersionMajor, Is.EqualTo(0));
            Assert.That(request.VersionMinor, Is.EqualTo(3));
            Assert.That(request.TestMode, Is.False);
            Assert.That(request.Download, Is.False);
            Assert.That(request.FileSize, Is.EqualTo(FILE_SIZE));
            // the first 16 bytes of the file are those of the first packet
            Assert.That(request.FileData, Is.EqualTo(FIRST_PACKET.Skip(5).Take(16).ToArray()));
            Assert.That(request.FileCrc, Is.EqualTo(0xC95D));
            Assert.That(request.PacketCrc, Is.EqualTo(0x1FB6));
            Assert.That(FtcCrc.CalculatePacketCrc(INITIATE_REQUEST), Is.EqualTo(request.PacketCrc));
        }
        // built again it is the same message, PacketCRC included
        var built = FileTransferModule.initiatePacket(1, 1, 0, 3, false, false, FILE_SIZE, request!.FileData, 0xC95D);
        Assert.That(PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_INITIATE, built), Is.EqualTo(INITIATE_REQUEST));
    }

    [Test]
    public void TestInitiate_Response()
    {
        var response = parse(ERDM_Command.SET_COMMAND_RESPONSE, ERDM_Parameter.FTC_INITIATE, INITIATE_RESPONSE) as FtcInitiateResponse;
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));
            Assert.That(response.ResponseData, Is.EqualTo(0));
            Assert.That(response.SessionId, Is.EqualTo(1));
            Assert.That(response.FileId, Is.EqualTo(1));
            Assert.That(response.VersionMajor, Is.EqualTo(0));
            Assert.That(response.VersionMinor, Is.EqualTo(3));
            Assert.That(response.FileSize, Is.EqualTo(FILE_SIZE));
            Assert.That(response.Capabilities, Is.EqualTo(ERDM_FtcCapabilities.ACCEPT_UPLOAD | ERDM_FtcCapabilities.PROCESS_FILECRC | ERDM_FtcCapabilities.PROCESS_PACKETCRC));
            Assert.That(response.DataOffset, Is.EqualTo(0));
            Assert.That(response.TransferBlockSize, Is.EqualTo(224));
            Assert.That(response.InitialDelayTime, Is.EqualTo(300));
            Assert.That(response.InterPacketDelayTime, Is.EqualTo(60));
            Assert.That(response.AccumulatedByteCount, Is.EqualTo(0));
            Assert.That(response.AccumulatedByteDelayTime, Is.EqualTo(0));
            Assert.That(response.ValidationDelayTime, Is.EqualTo(300));
            Assert.That(response.MaxInterPacketDelayTime, Is.EqualTo(300));
        }
    }

    [TestCase(nameof(FIRST_PACKET), 0u, 224, (ushort)0x93D2)]
    [TestCase(nameof(LAST_PACKET), 0x0005C260u, 72, (ushort)0xEE1D)]
    public void TestUpload_Packet(string name, uint offset, int length, ushort packetCrc)
    {
        byte[] payload = name == nameof(FIRST_PACKET) ? FIRST_PACKET : LAST_PACKET;
        var packet = parse(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_TRANSFER_UPLOAD, payload) as FtcTransferUploadSetRequest;
        Assert.That(packet, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(packet!.SessionId, Is.EqualTo(1));
            Assert.That(packet.DataOffset, Is.EqualTo(offset));
            Assert.That(packet.Data, Has.Length.EqualTo(length));
            Assert.That(packet.PacketCrc, Is.EqualTo(packetCrc));
            Assert.That(FtcCrc.CalculatePacketCrc(payload), Is.EqualTo(packetCrc));
            Assert.That(offset + length, Is.LessThanOrEqualTo(FILE_SIZE));
        }
        // built again it is the same message
        var built = FileTransferModule.uploadPacket(1, offset, packet!.Data);
        Assert.That(PayloadTestTools.SetRequestData(ERDM_Parameter.FTC_TRANSFER_UPLOAD, built), Is.EqualTo(payload));
    }

    [Test]
    public void TestUpload_Responses()
    {
        var first = parse(ERDM_Command.SET_COMMAND_RESPONSE, ERDM_Parameter.FTC_TRANSFER_UPLOAD, FIRST_PACKET_RESPONSE) as FtcTransferUploadResponse;
        var last = parse(ERDM_Command.SET_COMMAND_RESPONSE, ERDM_Parameter.FTC_TRANSFER_UPLOAD, LAST_PACKET_RESPONSE) as FtcTransferUploadResponse;
        Assert.That(first, Is.Not.Null);
        Assert.That(last, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            // the offset of the next packet
            Assert.That(first!.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            Assert.That(first.DataOffset, Is.EqualTo(224));
            Assert.That(last!.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.TRANSFER_COMPLETE));
            Assert.That(last.DataOffset, Is.EqualTo(FILE_SIZE));
        }
    }

    [Test]
    public void TestCommit()
    {
        var request = parse(ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_COMMIT, COMMIT_REQUEST) as FtcCommitRequest;
        var response = parse(ERDM_Command.SET_COMMAND_RESPONSE, ERDM_Parameter.FTC_COMMIT, COMMIT_RESPONSE) as FtcCommitResponse;
        Assert.That(request, Is.Not.Null);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(request!.SessionId, Is.EqualTo(1));
            Assert.That(request.TestMode, Is.False);
            Assert.That(request.Download, Is.False);

            Assert.That(response!.ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.STATUS_OK));
            // the commit time in ms, nothing is sent to the device meanwhile
            Assert.That(response.ResponseData, Is.EqualTo(45000));
            Assert.That(response.TestMode, Is.False);
            Assert.That(response.Download, Is.False);
            // the FileCRC of SET:FTC_INITIATE
            Assert.That(response.CalculatedFileCrc, Is.EqualTo(0xC95D));
            Assert.That(response.ExpectedUid, Is.EqualTo(DEVICE_UID));
        }
    }

    private static object? parse(ERDM_Command command, ERDM_Parameter parameter, byte[] payload)
    {
        var message = new RDMMessage()
        {
            Command = command,
            SourceUID = command.HasFlag(ERDM_Command.RESPONSE) ? DEVICE_UID : new UID(0x08A4, 0),
            DestUID = command.HasFlag(ERDM_Command.RESPONSE) ? new UID(0x08A4, 0) : DEVICE_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = payload,
        };
        return message.Value;
    }
}
