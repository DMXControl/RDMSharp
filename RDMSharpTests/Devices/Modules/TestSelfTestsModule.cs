using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The self tests of E1.20: PERFORM_SELFTEST, SELF_TEST_DESCRIPTION and SELFTEST_ENHANCED.
/// - A self test runs for its duration and ends by itself, SELF_TEST_OFF ends it earlier, SELF_TEST_ALL runs all.
/// - A self test the device does not have is answered with DATA_OUT_OF_RANGE and starts nothing.
/// - A remote device learns the self tests and their state and starts and stops them; it follows a running self test.
/// </summary>
public class TestSelfTestsModule
{
    private SelfTestMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.PERFORM_SELFTEST, 333);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.PERFORM_SELFTEST, 555);
    private static readonly RDMSelfTestDescription LAMP = new RDMSelfTestDescription(1, "Lamp");
    private static readonly RDMSelfTestDescription MOTORS = new RDMSelfTestDescription(2, "Motors");
    private static readonly GetSelfTestEnhancedResponse ENHANCED = new GetSelfTestEnhancedResponse(0,
        new SelfTestEnhancedEntry(1, 0, true, false, false, false, false, false, 0),
        new SelfTestEnhancedEntry(2, 0, true, true, true, false, false, true, 0));

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new SelfTestMockDevice(DEVCIE_UID, new SelfTestsModule(ENHANCED, LAMP, MOTORS) { TestDuration = TimeSpan.FromSeconds(1) });
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private SelfTestsModule tests => generated!.Modules.OfType<SelfTestsModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(tests.DisplayName, Is.EqualTo("Self Tests"));
    }

    [Test]
    public void TestGet()
    {
        var response = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.SELF_TEST_DESCRIPTION, PayloadTestTools.GetRequestData(ERDM_Parameter.SELF_TEST_DESCRIPTION, (byte)2));
        Assert.That(response.Value, Is.EqualTo(MOTORS));
        response = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.SELF_TEST_DESCRIPTION, PayloadTestTools.GetRequestData(ERDM_Parameter.SELF_TEST_DESCRIPTION, (byte)3));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));

        Assert.That(request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PERFORM_SELFTEST).Value, Is.False);
        Assert.That(request(ERDM_Command.GET_COMMAND, ERDM_Parameter.SELFTEST_ENHANCED).Value, Is.EqualTo(ENHANCED));
        Assert.That(tests.Tests, Is.EquivalentTo(new Dictionary<byte, string> { { 1, "Lamp" }, { 2, "Motors" } }));
    }

    [Test]
    public async Task TestRunEndsByItself()
    {
        Assert.That(set(1).ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tests.IsActive, Is.True);
            Assert.That(tests.RunningTest, Is.EqualTo(1));
            Assert.That(request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PERFORM_SELFTEST).Value, Is.True);
        }
        await Wait.UntilAsync(() => tests.IsActive == false);
        Assert.That(tests.RunningTest, Is.Null);
    }

    [Test]
    public void TestStopAndAll()
    {
        Assert.That(set(SelfTestsModule.SelfTestAll).ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(tests.RunningTest, Is.EqualTo(SelfTestsModule.SelfTestAll));
        Assert.That(set(SelfTestsModule.SelfTestOff).ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(tests.IsActive, Is.False);

        var response = set(7);
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        Assert.That(tests.IsActive, Is.False, "no self test 7");
    }

    [Test]
    public void TestSetEnhanced()
    {
        var changed = new GetSelfTestEnhancedResponse(0, new SelfTestEnhancedEntry(1, 3, true, false, false, false, false, false, 0x0042));
        Assert.That(tests.SetEnhanced(changed));
        Assert.That(request(ERDM_Command.GET_COMMAND, ERDM_Parameter.SELFTEST_ENHANCED).Value, Is.EqualTo(changed));
        Assert.That(tests.Enhanced, Is.EqualTo(changed));
    }

    [Test]
    public void TestWithoutEnhanced()
    {
        using var device = new SelfTestMockDevice(new UID(DEVCIE_UID.ManufacturerID, 556), new SelfTestsModule(LAMP));
        var module = device.Modules.OfType<SelfTestsModule>().Single();
        Assert.That(module.SupportedParameters, Does.Not.Contain(ERDM_Parameter.SELFTEST_ENHANCED));
        Assert.That(module.SupportsEnhanced, Is.False);
    }

    [Test]
    public void TestInvalidInitialValues_Throw()
    {
        Assert.Throws<ArgumentException>(() => new SelfTestsModule());
        Assert.Throws<ArgumentOutOfRangeException>(() => new SelfTestsModule(new RDMSelfTestDescription(0, "Off")));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SelfTestsModule(new RDMSelfTestDescription(255, "All")));
        Assert.Throws<ArgumentException>(() => new SelfTestsModule(LAMP, LAMP));
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<SelfTestsModule>().Single();
        await Wait.UntilAsync(() => module.Tests.Count == 2 && module.IsActive is not null && module.Enhanced is not null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Tests, Is.EquivalentTo(new Dictionary<byte, string> { { 1, "Lamp" }, { 2, "Motors" } }));
            Assert.That(module.IsActive, Is.False);
            Assert.That(module.SupportsEnhanced, Is.True);
            Assert.That(module.Enhanced, Is.EqualTo(ENHANCED));
        }

        Assert.That(await module.Run(2), Is.True);
        await Wait.UntilAsync(() => module.IsActive == true);
        Assert.That(tests.RunningTest, Is.EqualTo(2));
        // the device ends it after a second: the module follows it without the regular update
        await Wait.UntilAsync(() => module.IsActive == false);

        Assert.That(await module.RunAll(), Is.True);
        await Wait.UntilAsync(() => tests.RunningTest == SelfTestsModule.SelfTestAll);
        Assert.That(await module.Stop(), Is.True);
        await Wait.UntilAsync(() => module.IsActive == false && tests.IsActive == false);
        Assert.That(await module.Run(9), Is.False, "no self test 9");
    }

    private RDMMessage set(byte number) => request(ERDM_Command.SET_COMMAND, ERDM_Parameter.PERFORM_SELFTEST,
        PayloadTestTools.SetRequestData(ERDM_Parameter.PERFORM_SELFTEST, number));

    private RDMMessage request(ERDM_Command command, ERDM_Parameter parameter, byte[]? data = null)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data ?? Array.Empty<byte>(),
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    class SelfTestMockDevice : MockGeneratedDevice1
    {
        public SelfTestMockDevice(UID uid, SelfTestsModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
