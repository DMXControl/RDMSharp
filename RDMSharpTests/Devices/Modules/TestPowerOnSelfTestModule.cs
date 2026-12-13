using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// POWER_ON_SELF_TEST (E1.37-1): the self test at power on, 0x00 disabled, 0x01 enabled, other values are rejected.
/// </summary>
public class TestPowerOnSelfTestModule
{
    private SelfTestMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.POWER_ON_SELF_TEST, 411);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.POWER_ON_SELF_TEST, 412);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new SelfTestMockDevice(DEVCIE_UID, new PowerOnSelfTestModule(true));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private PowerOnSelfTestModule selfTest => generated!.Modules.OfType<PowerOnSelfTestModule>().Single();

    [Test]
    public void TestGetAndSet()
    {
        Assert.That(selfTest.DisplayName, Is.EqualTo("Power On Self Test"));
        var response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.Value, Is.EqualTo(PowerOnSelfTestModule.Enabled));
        Assert.That(selfTest.IsEnabled, Is.True);

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.POWER_ON_SELF_TEST, PowerOnSelfTestModule.Disabled));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(selfTest.IsEnabled, Is.False);

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.POWER_ON_SELF_TEST, (byte)2));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        Assert.That(selfTest.IsEnabled, Is.False);
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<PowerOnSelfTestModule>().Single();
        await Wait.UntilAsync(() => module.IsEnabled is not null);
        Assert.That(module.IsEnabled, Is.True);

        Assert.That(await module.SetEnabled(false), Is.True);
        await Wait.UntilAsync(() => module.IsEnabled == false);
        Assert.That(selfTest.IsEnabled, Is.False);
    }

    private RDMMessage request(ERDM_Command command, byte[] data, ERDM_Parameter parameter = ERDM_Parameter.POWER_ON_SELF_TEST)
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

    class SelfTestMockDevice : MockGeneratedDevice1
    {
        public SelfTestMockDevice(UID uid, PowerOnSelfTestModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
