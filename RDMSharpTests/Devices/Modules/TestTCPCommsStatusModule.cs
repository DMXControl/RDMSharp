using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Net;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The TCP connections of E1.33 (TCP_COMMS_STATUS): one entry per Scope with the Broker and the count of unhealthy TCP events.
/// - A SET with a Scope resets its count; a Scope the device does not have is answered with UNKNOWN_SCOPE (E1.33 7.6.3).
/// - A remote device learns the entries and resets a count.
/// </summary>
public class TestTCPCommsStatusModule
{
    private CommsMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.TCP_COMMS_STATUS, 333);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.TCP_COMMS_STATUS, 555);
    private static readonly TCPCommsEntry DEFAULT = new TCPCommsEntry("default", IPAddress.Parse("10.0.0.5"), 8888, 3);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new CommsMockDevice(DEVCIE_UID, new TCPCommsStatusModule(DEFAULT));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private TCPCommsStatusModule comms => generated!.Modules.OfType<TCPCommsStatusModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(comms.DisplayName, Is.EqualTo("TCP Communication Status"));
    }

    [Test]
    public void TestGet()
    {
        var response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.PDL, Is.EqualTo(TCPCommsEntry.PDL));
        Assert.That(response.Value, Is.EqualTo(new[] { DEFAULT }));
        Assert.That(comms.Entries.Single().IsConnected);
    }

    [Test]
    public void TestSetResetsTheCount()
    {
        var response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.TCP_COMMS_STATUS, "default"));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(comms.Entries.Single().UnhealthyTCPEvents, Is.EqualTo(0));
        Assert.That(comms.Entries.Single().BrokerPort, Is.EqualTo(8888), "only the count");

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.TCP_COMMS_STATUS, "elsewhere"));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.UNKNOWN_SCOPE));
    }

    [Test]
    public void TestConnectionAndEvents()
    {
        Assert.That(comms.CountUnhealthyEvent("default"));
        Assert.That(comms.Entries.Single().UnhealthyTCPEvents, Is.EqualTo(4));
        Assert.That(comms.SetConnection("default", null, 8888));
        Assert.That(comms.Entries.Single().IsConnected, Is.False);
        Assert.That(comms.Entries.Single().BrokerPort, Is.EqualTo(0), "no connection: no port");
        Assert.That(comms.SetConnection("other", IPAddress.Loopback, 1), Is.False);
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<TCPCommsStatusModule>().Single();
        await Wait.UntilAsync(() => module.Entries.Count == 1);
        Assert.That(module.Entries.Single(), Is.EqualTo(DEFAULT));

        Assert.That(await module.ResetUnhealthyEvents("default"), Is.True);
        await Wait.UntilAsync(() => module.Entries.SingleOrDefault()?.UnhealthyTCPEvents == 0);
        Assert.That(comms.Entries.Single().UnhealthyTCPEvents, Is.EqualTo(0));
    }

    private RDMMessage request(ERDM_Command command, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.TCP_COMMS_STATUS,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    class CommsMockDevice : MockGeneratedDevice1
    {
        public CommsMockDevice(UID uid, TCPCommsStatusModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
