using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// COMMS_STATUS_NSC (E1.37-5): the statistics of the DMX packets, a part of them supported only, a SET without data clears them.
/// </summary>
public class TestCommsStatusNscModule
{
    private NscMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.COMMS_STATUS_NSC, 411);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.COMMS_STATUS_NSC, 412);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        // no checksum: a device supports a part of the statistics only
        generated = new NscMockDevice(DEVCIE_UID, new CommsStatusNscModule(checksum: false));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private CommsStatusNscModule nsc => generated!.Modules.OfType<CommsStatusNscModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(nsc.DisplayName, Is.EqualTo("DMX Statistics"));
    }

    [Test]
    public void TestCount()
    {
        nsc.CountPacket(512, 1234);
        nsc.CountPacket(24, 99);
        nsc.CountPacket(100, 7);
        nsc.CountError();

        var response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        var status = (GetCommunicationStatusNullStartCodeResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status.AdditiveChecksumSupported, Is.False);
            Assert.That(status.AdditiveChecksumOfMostRecentPacket, Is.Null);
            Assert.That(status.PacketCount, Is.EqualTo(3));
            Assert.That(status.MostRecentSlotCount, Is.EqualTo(100));
            Assert.That(status.MinimumSlotCount, Is.EqualTo(24));
            Assert.That(status.MaximumSlotCount, Is.EqualTo(512));
            Assert.That(status.NumberOfPacketsWithAnError, Is.EqualTo(1));
        }
    }

    [Test]
    public void TestSetClears()
    {
        nsc.CountPacket(512, 1);
        var response = request(ERDM_Command.SET_COMMAND, Array.Empty<byte>());
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(nsc.Status.PacketCount, Is.EqualTo(0));
        Assert.That(nsc.Status.MaximumSlotCount, Is.EqualTo(0));

        // the first packet after clearing sets the lowest slot count, not the 0 of the cleared statistics
        nsc.CountPacket(24, 1);
        Assert.That(nsc.Status.MinimumSlotCount, Is.EqualTo(24));

        response = request(ERDM_Command.SET_COMMAND, new byte[] { 0x01 });
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR), "a SET has no data");
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        nsc.CountPacket(512, 1);
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<CommsStatusNscModule>().Single();
        await Wait.UntilAsync(() => module.Status is not null);
        Assert.That(module.Status!.PacketCount, Is.EqualTo(1));
        Assert.That(module.Status.AdditiveChecksumOfMostRecentPacket, Is.Null);

        Assert.That(await module.Clear(), Is.True);
        await Wait.UntilAsync(() => module.Status?.PacketCount == 0);
        Assert.That(module.Status!.PacketCount, Is.EqualTo(0));
        Assert.That(nsc.Status.PacketCount, Is.EqualTo(0));
    }

    private RDMMessage request(ERDM_Command command, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.COMMS_STATUS_NSC,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    class NscMockDevice : MockGeneratedDevice1
    {
        public NscMockDevice(UID uid, CommsStatusNscModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
