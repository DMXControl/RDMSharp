using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The dimmer of E1.37-1: DIMMER_INFO (GET), MINIMUM_LEVEL and MAXIMUM_LEVEL (GET/SET).
/// - A level outside the limits of DIMMER_INFO is answered with DATA_OUT_OF_RANGE and changes nothing.
/// - Without split levels the decreasing minimum is the increasing one.
/// - A remote device learns the values and sets them.
/// </summary>
public class TestDimmerModule
{
    private DimmerMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.DIMMER_INFO, 333);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.DIMMER_INFO, 555);

    private static readonly RDMDimmerInfo INFO = new RDMDimmerInfo(
        minimumLevelLowerLimit: 0,
        minimumLevelUpperLimit: 1000,
        maximumLevelLowerLimit: 2000,
        maximumLevelUpperLimit: 4000,
        numberOfSupportedCurves: 0,
        levelsResolution: 16,
        minimumLevelSplitLevelsSupported: false);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new DimmerMockDevice(DEVCIE_UID, new DimmerModule(INFO, new RDMMinimumLevel(100, 100, false), 3000));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private DimmerModule dimmer => generated!.Modules.OfType<DimmerModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(dimmer.DisplayName, Is.EqualTo("Dimmer"));
    }

    [Test, DependsOnTest(nameof(TestDisplayName))]
    public void TestGet()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(get(ERDM_Parameter.DIMMER_INFO).Value, Is.EqualTo(INFO));
            Assert.That(get(ERDM_Parameter.MINIMUM_LEVEL).Value, Is.EqualTo(new RDMMinimumLevel(100, 100, false)));
            Assert.That(get(ERDM_Parameter.MAXIMUM_LEVEL).Value, Is.EqualTo((ushort)3000));
            Assert.That(dimmer.Info, Is.EqualTo(INFO));
            Assert.That(dimmer.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(100, 100, false)));
            Assert.That(dimmer.MaximumLevel, Is.EqualTo(3000));
        }
    }

    [Test, DependsOnTest(nameof(TestGet))]
    public void TestSetMinimumLevel()
    {
        assertAck(set(ERDM_Parameter.MINIMUM_LEVEL, new RDMMinimumLevel(1000, 1000, true)));
        Assert.That(dimmer.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(1000, 1000, true)));
        Assert.That(get(ERDM_Parameter.MINIMUM_LEVEL).Value, Is.EqualTo(new RDMMinimumLevel(1000, 1000, true)));

        assertNack(set(ERDM_Parameter.MINIMUM_LEVEL, new RDMMinimumLevel(1001, 1001, false)), ERDM_NackReason.DATA_OUT_OF_RANGE);
        Assert.That(dimmer.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(1000, 1000, true)), "a level outside the limits changes nothing");
    }

    [Test, DependsOnTest(nameof(TestSetMinimumLevel))]
    public void TestSetMinimumLevel_WithoutSplitLevels_TheDecreasingIsTheIncreasing()
    {
        assertAck(set(ERDM_Parameter.MINIMUM_LEVEL, new RDMMinimumLevel(200, 500, false)));
        Assert.That(dimmer.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(200, 200, false)));
    }

    [Test, DependsOnTest(nameof(TestGet))]
    public void TestSetMaximumLevel()
    {
        assertAck(set(ERDM_Parameter.MAXIMUM_LEVEL, (ushort)2000));
        Assert.That(dimmer.MaximumLevel, Is.EqualTo(2000));
        Assert.That(get(ERDM_Parameter.MAXIMUM_LEVEL).Value, Is.EqualTo((ushort)2000));

        assertNack(set(ERDM_Parameter.MAXIMUM_LEVEL, (ushort)1999), ERDM_NackReason.DATA_OUT_OF_RANGE);
        assertNack(set(ERDM_Parameter.MAXIMUM_LEVEL, (ushort)4001), ERDM_NackReason.DATA_OUT_OF_RANGE);
        Assert.That(dimmer.MaximumLevel, Is.EqualTo(2000), "a level outside the limits changes nothing");
    }

    [Test]
    public async Task TestSplitLevels()
    {
        generated!.Dispose();
        var info = new RDMDimmerInfo(0, 1000, 2000, 4000, 0, 16, true);
        generated = new DimmerMockDevice(DEVCIE_UID, new DimmerModule(info));
        while (!generated.IsInitialized)
            await Task.Delay(100);
        assertAck(set(ERDM_Parameter.MINIMUM_LEVEL, new RDMMinimumLevel(200, 500, false)));
        Assert.That(dimmer.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(200, 500, false)));
    }

    [Test]
    public void TestInitialLevelOutsideTheLimits_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DimmerModule(INFO, new RDMMinimumLevel(1001, 1001, false)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DimmerModule(INFO, maximumLevel: 1999));
    }

    [Test, Retry(3), DependsOnTest(nameof(TestSetMaximumLevel))]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<DimmerModule>().Single();
        await Wait.UntilAsync(() => module.Info is not null && module.MinimumLevel is not null && module.MaximumLevel is not null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Info, Is.EqualTo(INFO));
            Assert.That(module.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(100, 100, false)));
            Assert.That(module.MaximumLevel, Is.EqualTo(3000));
        }

        Assert.That(await module.SetMaximumLevel(2500), Is.True);
        Assert.That(await module.SetMinimumLevel(300, 300, true), Is.True);
        await Wait.UntilAsync(() => module.MaximumLevel == 2500 && dimmer.MaximumLevel == 2500
            && Equals(module.MinimumLevel, new RDMMinimumLevel(300, 300, true)) && Equals(dimmer.MinimumLevel, new RDMMinimumLevel(300, 300, true)));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dimmer.MaximumLevel, Is.EqualTo(2500));
            Assert.That(module.MaximumLevel, Is.EqualTo(2500));
            Assert.That(dimmer.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(300, 300, true)));
            Assert.That(module.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(300, 300, true)));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => module.SetMaximumLevel(5000).GetAwaiter().GetResult(), "the remote module checks the limits it read");
    }

    private RDMMessage get(ERDM_Parameter parameter)
    {
        var response = generated!.ProcessRequestMessage_Internal(createRequest(ERDM_Command.GET_COMMAND, parameter));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        return response;
    }
    private RDMMessage? set(ERDM_Parameter parameter, object value)
    {
        var request = createRequest(ERDM_Command.SET_COMMAND, parameter);
        request.ParameterData = PayloadTestTools.SetRequestData(parameter, value);
        return generated!.ProcessRequestMessage_Internal(request);
    }
    private static RDMMessage createRequest(ERDM_Command command, ERDM_Parameter parameter)
    {
        return new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
        };
    }
    private static void assertAck(RDMMessage? response)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));
        }
    }
    private static void assertNack(RDMMessage? response, ERDM_NackReason reason)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(reason));
        }
    }

    class DimmerMockDevice : MockGeneratedDevice1
    {
        public DimmerMockDevice(UID uid, DimmerModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
