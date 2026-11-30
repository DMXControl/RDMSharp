using RDMSharp.Metadata;
using RDMSharp.RDM.Device;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

public class TestFactoryDefaultModule
{
    private FactoryDefaultMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1f1f, 412312401);
    private static readonly UID DEVCIE_UID = new UID(13214, 801461847);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public void Setup()
    {
        var defines = MetadataFactory.GetMetadataDefineVersions();
        Assert.That(defines, Is.Not.Null);
        generated = new FactoryDefaultMockDevice(DEVCIE_UID);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    [Test]
    public void TestDisplayName()
    {
        Assert.That(generated, Is.Not.Null);
        var factoryDefaultsModule = generated.Modules.OfType<FactoryDefaultsModule>().Single();
        Assert.That(factoryDefaultsModule, Is.Not.Null);
        Assert.That(factoryDefaultsModule.DisplayName, Is.EqualTo("Factory Defaults"));
    }

    [Test, DependsOnTest(nameof(TestDisplayName))]
    public async Task TestGetFACTORY_DEFAULTS()
    {
        #region Test Basic
        Assert.That(generated, Is.Not.Null);

        var factoryDefaultsModule = generated.Modules.OfType<FactoryDefaultsModule>().Single();
        Assert.That(factoryDefaultsModule, Is.Not.Null);
        Assert.That(factoryDefaultsModule.FactoryDefaults, Is.False);
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.FACTORY_DEFAULTS,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.FACTORY_DEFAULTS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.False);
            Assert.That(factoryDefaultsModule.FactoryDefaults, Is.False);
        }
        #endregion

        #region Test Factory Defaults changed (GET)
        await factoryDefaultsModule.SetFactoryDefaults();
        Assert.That(factoryDefaultsModule.FactoryDefaults, Is.True);

        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.FACTORY_DEFAULTS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.True);
        }
        #endregion


        #region Test Factory Defaults changed (SET)
        generated.DMXAddress = 200;
        Assert.That(factoryDefaultsModule.FactoryDefaults, Is.False);
        request.Command = ERDM_Command.SET_COMMAND;
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.FACTORY_DEFAULTS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));

            Assert.That(factoryDefaultsModule.FactoryDefaults, Is.True);
        }
        request.Command = ERDM_Command.GET_COMMAND;
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.FACTORY_DEFAULTS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.True);
        }
        #endregion
    }

    [Test, DependsOnTest(nameof(TestGetFACTORY_DEFAULTS))]
    public async Task TestRemoteDevice()
    {
        Assert.That(generated, Is.Not.Null);
        var generatedModule = generated.Modules.OfType<FactoryDefaultsModule>().Single();
        Assert.That(generatedModule, Is.Not.Null);
        Assert.That(generatedModule.FactoryDefaults, Is.False);

        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<FactoryDefaultsModule>().Single();
        Assert.That(module, Is.Not.Null);
        Assert.That(module.FactoryDefaults, Is.False);

        await module.SetFactoryDefaults();
        await Wait.UntilAsync(() =>
            Wait.Holds(generatedModule.FactoryDefaults, Is.True)
            && Wait.Holds(module.FactoryDefaults, Is.True));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(generatedModule.FactoryDefaults, Is.True);
            Assert.That(module.FactoryDefaults, Is.True);
        }
    }
    /// <summary>
    /// A SET of a setting (here the DMX address) takes the device away from its factory defaults: the remote device reads FACTORY_DEFAULTS
    /// again at once, not with the next regular update (here 10 minutes, so only the reading after the SET can give the new value).
    /// </summary>
    [Test]
    public async Task TestRemoteDevice_SettingReadsFactoryDefaultsAgain()
    {
        Assert.That(generated, Is.Not.Null);
        var generatedModule = generated.Modules.OfType<FactoryDefaultsModule>().Single();
        await generatedModule.SetFactoryDefaults();
        Assert.That(generatedModule.FactoryDefaults, Is.True);

        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        await Wait.UntilAsync(() => mockDevice.IsInitialized);
        var module = mockDevice.Modules.OfType<FactoryDefaultsModule>().Single();
        await Wait.UntilAsync(() => module.FactoryDefaults);
        Assert.That(module.FactoryDefaults, Is.True);

        using (new SlowRegularUpdates())
        {
            await mockDevice.SetParameter(ERDM_Parameter.DMX_START_ADDRESS, (ushort)100);
            Assert.That(generatedModule.FactoryDefaults, Is.False, "the device is not at its defaults any more");
            await Wait.UntilAsync(() => !module.FactoryDefaults, 3000);
            Assert.That(module.FactoryDefaults, Is.False, "FACTORY_DEFAULTS read again after the SET");
        }
    }

    /// <summary>
    /// FACTORY_DEFAULTS sets the values of the device back (here the DMX address): the remote device reads all values again at once,
    /// not with the next regular update (here 10 minutes).
    /// </summary>
    [Test]
    public async Task TestRemoteDevice_FactoryDefaultsReadAllValuesAgain()
    {
        Assert.That(generated, Is.Not.Null);
        generated.DMXAddress = 200;

        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        await Wait.UntilAsync(() => mockDevice.IsInitialized);
        await Wait.UntilAsync(() => Equals(mockDevice.GetAllParameterValues()[ERDM_Parameter.DMX_START_ADDRESS], (ushort)200));
        Assert.That(mockDevice.GetAllParameterValues()[ERDM_Parameter.DMX_START_ADDRESS], Is.EqualTo((ushort)200));
        var module = mockDevice.Modules.OfType<FactoryDefaultsModule>().Single();

        using (new SlowRegularUpdates())
        {
            Assert.That(await module.SetFactoryDefaults(), Is.True);
            Assert.That(generated.DMXAddress, Is.EqualTo(FactoryDefaultMockDevice.DefaultAddress), "the device set its address back");
            await Wait.UntilAsync(() => Equals(mockDevice.GetAllParameterValues()[ERDM_Parameter.DMX_START_ADDRESS], FactoryDefaultMockDevice.DefaultAddress), 3000);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(mockDevice.GetAllParameterValues()[ERDM_Parameter.DMX_START_ADDRESS], Is.EqualTo(FactoryDefaultMockDevice.DefaultAddress));
                Assert.That(module.FactoryDefaults, Is.True);
            }
        }
    }

    /// <summary>
    /// A device that lists FACTORY_DEFAULTS in SUPPORTED_PARAMETERS but answers it with UNKNOWN_PID. The first request gets no answer
    /// (lost): the modules are created from the list with FACTORY_DEFAULTS, the UNKNOWN_PID comes only with the request asked again.
    /// The module is taken away then, the model takes the parameter as not supported.
    /// </summary>
    [Test]
    public async Task TestRemoteDevice_UnknownPidTakesTheModuleAway()
    {
        // a manufacturer of its own: the model (shared by the devices of a model) of the other tests keeps FACTORY_DEFAULTS
        var uid = new UID(0x7A11, 0x00000042);
        int factoryDefaultsRequests = 0;
        using var timeouts = new ShortTimeouts();
        GlobalTestSetup.DropRequest = message => message.DestUID == uid && message.Parameter == ERDM_Parameter.FACTORY_DEFAULTS
                                                 && Interlocked.Increment(ref factoryDefaultsRequests) == 1;
        try
        {
            using var listingDevice = new MockGeneratedDevice1(uid, new IModule[] { new ListedButUnknownModule() });
            using MockDevice mockDevice = new MockDevice(uid);
            await Wait.UntilAsync(() => mockDevice.AllDataPulled);
            Assert.That(mockDevice.AllDataPulled, Is.True);

            await Wait.UntilAsync(() => factoryDefaultsRequests >= 2 && !mockDevice.Modules.OfType<FactoryDefaultsModule>().Any(), 8000);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(factoryDefaultsRequests, Is.GreaterThanOrEqualTo(2), "asked again after the lost answer");
                Assert.That(mockDevice.Modules.OfType<FactoryDefaultsModule>(), Is.Empty, "the module of a parameter the device does not know");
                Assert.That(mockDevice.DeviceModel!.GetSupportedParameters().Select(p => p.Parameter), Does.Not.Contain(ERDM_Parameter.FACTORY_DEFAULTS));
                Assert.That(mockDevice.Modules.OfType<DMX_StartAddressModule>(), Is.Not.Empty, "the other modules stay");

                // how the requests ended, as the metadata of the device counts them
                var metadata = mockDevice.ParameterMetadataBag[ERDM_Parameter.FACTORY_DEFAULTS];
                Assert.That(metadata.NackCounts.TryGetValue(ERDM_NackReason.UNKNOWN_PID, out int unknown) ? unknown : 0, Is.GreaterThanOrEqualTo(1));
                Assert.That(metadata.AnsweredCount, Is.Zero);
                Assert.That(metadata.LastOutcome, Is.EqualTo(EParameterRequestOutcome.Nack));
                Assert.That(metadata.LastNackReason, Is.EqualTo(ERDM_NackReason.UNKNOWN_PID));
                Assert.That(mockDevice.ParameterMetadataBag[ERDM_Parameter.DEVICE_LABEL].AnsweredCount, Is.GreaterThanOrEqualTo(1), "a parameter that works");
            }
        }
        finally
        {
            GlobalTestSetup.DropRequest = null;
        }
    }

    /// <summary>Lists FACTORY_DEFAULTS (as one of its parameters) and answers every request of it with UNKNOWN_PID.</summary>
    private sealed class ListedButUnknownModule : AbstractParameterIDModule
    {
        public ListedButUnknownModule() : base("ListedButUnknown", ERDM_Parameter.FACTORY_DEFAULTS)
        {
        }

        public override string DisplayName => "Listed, but UNKNOWN_PID";

        public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command) => parameter == ERDM_Parameter.FACTORY_DEFAULTS;

        protected override RDMMessage handleRequest(RDMMessage message) => new RDMMessage(ERDM_NackReason.UNKNOWN_PID)
        {
            DestUID = message.SourceUID,
            SourceUID = message.DestUID,
            Command = message.Command | ERDM_Command.RESPONSE,
            Parameter = message.Parameter,
        };
    }

    /// <summary>The regular update of the parameters of a remote device as slow as 10 minutes (the test setup makes it 30 ms); set back when disposed.</summary>
    private sealed class SlowRegularUpdates : IDisposable
    {
        private readonly int nonQueuedUpdateTime = GlobalTimers.Instance.NonQueuedUpdateTime;
        private readonly int parameterUpdateTimeLimit = GlobalTimers.Instance.ParameterUpdateTimeLimit;
        private readonly int parameterUpdateTimerInterval = GlobalTimers.Instance.ParameterUpdateTimerInterval;

        public SlowRegularUpdates()
        {
            GlobalTimers.Instance.NonQueuedUpdateTime = 600000;
            GlobalTimers.Instance.ParameterUpdateTimeLimit = -1;
            GlobalTimers.Instance.ParameterUpdateTimerInterval = 600000;
        }

        public void Dispose()
        {
            GlobalTimers.Instance.NonQueuedUpdateTime = nonQueuedUpdateTime;
            GlobalTimers.Instance.ParameterUpdateTimeLimit = parameterUpdateTimeLimit;
            GlobalTimers.Instance.ParameterUpdateTimerInterval = parameterUpdateTimerInterval;
        }
    }

    /// <summary>A device with factory defaults; like a real one, it sets its DMX address back to 1 when they are set.</summary>
    class FactoryDefaultMockDevice : MockGeneratedDevice1
    {
        public const ushort DefaultAddress = 1;
        private bool settingBack;

        public FactoryDefaultMockDevice(UID uid) : base(uid, new IModule[] { new FactoryDefaultsModule() })
        {
            var module = Modules.OfType<FactoryDefaultsModule>().Single();
            module.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(FactoryDefaultsModule.FactoryDefaults) || !module.FactoryDefaults || settingBack || DMXAddress == DefaultAddress)
                    return;
                settingBack = true;
                DMXAddress = DefaultAddress; // takes the device away from its defaults (the module) ...
                _ = module.SetFactoryDefaults(); // ... so they are set again
                settingBack = false;
            };
        }
    }
}