using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// BROKER_STATUS (E1.33): the state of a Broker. A SET takes DISABLED or ACTIVE, STANDBY is out of range, a Broker that does not allow
/// the SET answers it with ACTION_NOT_SUPPORTED (E1.33 7.6.4).
/// </summary>
public class TestBrokerStatusModule
{
    private BrokerMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.BROKER_STATUS, 421);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.BROKER_STATUS, 422);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new BrokerMockDevice(DEVCIE_UID, new BrokerStatusModule(true, ERDM_BrokerStatus.ACTIVE));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private BrokerStatusModule broker => generated!.Modules.OfType<BrokerStatusModule>().Single();

    [Test]
    public void TestGetAndSet()
    {
        Assert.That(broker.DisplayName, Is.EqualTo("Broker Status"));
        var response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.Value, Is.EqualTo(new GetBrokerStatusResponse(true, ERDM_BrokerStatus.ACTIVE)));

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.BROKER_STATUS, ERDM_BrokerStatus.DISABLED));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(broker.State, Is.EqualTo(ERDM_BrokerStatus.DISABLED));

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.BROKER_STATUS, ERDM_BrokerStatus.STANDBY));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));

        Assert.That(broker.ChangeState(ERDM_BrokerStatus.STANDBY), "the Broker itself goes to standby");
        Assert.That(broker.State, Is.EqualTo(ERDM_BrokerStatus.STANDBY));
    }

    [Test]
    public async Task TestSetNotAllowed()
    {
        generated!.Dispose();
        generated = new BrokerMockDevice(DEVCIE_UID, new BrokerStatusModule(false, ERDM_BrokerStatus.ACTIVE));
        while (!generated.IsInitialized)
            await Task.Delay(100);
        var response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.BROKER_STATUS, ERDM_BrokerStatus.DISABLED));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ACTION_NOT_SUPPORTED));
        Assert.That(broker.State, Is.EqualTo(ERDM_BrokerStatus.ACTIVE));
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<BrokerStatusModule>().Single();
        await Wait.UntilAsync(() => module.State is not null);
        Assert.That(module.SetAllowed, Is.True);

        Assert.That(await module.SetActive(false), Is.True);
        await Wait.UntilAsync(() => module.State == ERDM_BrokerStatus.DISABLED);
        Assert.That(broker.State, Is.EqualTo(ERDM_BrokerStatus.DISABLED));
    }

    private RDMMessage request(ERDM_Command command, byte[] data, ERDM_Parameter parameter = ERDM_Parameter.BROKER_STATUS)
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

    class BrokerMockDevice : MockGeneratedDevice1
    {
        public BrokerMockDevice(UID uid, BrokerStatusModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
