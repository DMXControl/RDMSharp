using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// COMMS_STATUS (E1.20): the counts of damaged packets, each stops at 0xFFFF, a SET without data clears them.
/// </summary>
public class TestCommsStatusModule
{
    private StatusMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.COMMS_STATUS, 401);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.COMMS_STATUS, 402);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new StatusMockDevice(DEVCIE_UID, new CommsStatusModule(2, 0, 0xFFFE));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private CommsStatusModule comms => generated!.Modules.OfType<CommsStatusModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(comms.DisplayName, Is.EqualTo("Communication Status"));
    }

    [Test]
    public void TestGetAndCount()
    {
        var response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMCommunicationStatus(2, 0, 0xFFFE)));

        comms.CountShortMessage();
        comms.CountLengthMismatch();
        comms.CountChecksumFail();
        comms.CountChecksumFail();
        Assert.That(comms.Status, Is.EqualTo(new RDMCommunicationStatus(3, 1, 0xFFFF)), "a count stops at 0xFFFF");
    }

    [Test]
    public void TestSetClears()
    {
        var response = request(ERDM_Command.SET_COMMAND, Array.Empty<byte>());
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(comms.Status, Is.EqualTo(new RDMCommunicationStatus()));

        response = request(ERDM_Command.SET_COMMAND, new byte[] { 0x01 });
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR), "a SET has no data");
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<CommsStatusModule>().Single();
        await Wait.UntilAsync(() => module.Status is not null);
        Assert.That(module.Status!.ShortMessage, Is.EqualTo(2));

        Assert.That(await module.Clear(), Is.True);
        await Wait.UntilAsync(() => module.Status?.ChecksumFail == 0);
        Assert.That(comms.Status, Is.EqualTo(new RDMCommunicationStatus()));
    }

    private RDMMessage request(ERDM_Command command, byte[] data, ERDM_Parameter parameter = ERDM_Parameter.COMMS_STATUS)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    class StatusMockDevice : MockGeneratedDevice1
    {
        public StatusMockDevice(UID uid, CommsStatusModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
