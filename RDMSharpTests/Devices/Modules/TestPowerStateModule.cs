using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

public class TestPowerStateModule
{
    private PowerStateModuleMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1f8f, 320933);
    private static readonly UID DEVCIE_UID = new UID(8211, 521500598);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        var defines = MetadataFactory.GetMetadataDefineVersions();
        Assert.That(defines, Is.Not.Null);
        generated = new PowerStateModuleMockDevice(DEVCIE_UID);
        while (!generated.IsInitialized)
            await Task.Delay(100);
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
        var powerStateModule = generated.Modules.OfType<PowerStateModule>().Single();
        Assert.That(powerStateModule, Is.Not.Null);
        Assert.That(powerStateModule.DisplayName, Is.EqualTo("Power State"));
    }

    [Test, DependsOnTest(nameof(TestDisplayName))]
    public async Task TestGetPOWER_STATE()
    {
        #region Test Basic
        Assert.That(generated, Is.Not.Null);

        var module = generated.Modules.OfType<PowerStateModule>().Single();
        Assert.That(module, Is.Not.Null);
        Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.NORMAL));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.POWER_STATE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.POWER_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.EqualTo(module.PowerState));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.NORMAL));
        }
        #endregion

        #region Test Power State changed (GET)
        module.PowerState = ERDM_PowerState.SHUTDOWN;
        Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN));
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.POWER_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.EqualTo(module.PowerState));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN));
        }
        #endregion


        #region Test Power State changed (SET)
        request.ParameterData = new byte[] { 0x00 }; // Requesting Power State SHUTDOWN
        request.Command = ERDM_Command.SET_COMMAND;
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.POWER_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.FULL_OFF));
        }
        request.Command = ERDM_Command.GET_COMMAND;
        request.ParameterData = Array.Empty<byte>(); // GET has no Parameter Data
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.POWER_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.EqualTo(module.PowerState));
        }

        request.ParameterData = new byte[] { 0x01 }; // Requesting Power State ON
        request.Command = ERDM_Command.SET_COMMAND;
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.POWER_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN));
        }

        request.Command = ERDM_Command.GET_COMMAND;
        request.ParameterData = Array.Empty<byte>(); // GET has no Parameter Data
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.POWER_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(1));
            Assert.That(response.Value, Is.EqualTo(module.PowerState));
        }

        #endregion
    }

    [Test, Retry(3), DependsOnTest(nameof(TestGetPOWER_STATE))]
    public async Task TestRemoteDevice()
    {
        Assert.That(generated, Is.Not.Null);
        var generatedModule = generated.Modules.OfType<PowerStateModule>().Single();
        Assert.That(generatedModule, Is.Not.Null);
        Assert.That(generatedModule.PowerState, Is.EqualTo(ERDM_PowerState.NORMAL));

        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);
        while (!mockDevice.AllDataPulled)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<PowerStateModule>().Single();
        Assert.That(module, Is.Not.Null);
        Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.NORMAL));
        SemaphoreSlim semaphoreSlim = new SemaphoreSlim(0, 1);
        module.PropertyChanged += (o, e) =>
        {
            semaphoreSlim.Release();
        };
        await module.SetPowerState(ERDM_PowerState.SHUTDOWN);
        await semaphoreSlim.WaitAsync();
        await Wait.UntilAsync(() =>
            Wait.Holds(generatedModule.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN))
            && Wait.Holds(module.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(generatedModule.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.SHUTDOWN));
        }

        module.PowerState = ERDM_PowerState.FULL_OFF;
        await semaphoreSlim.WaitAsync();
        await Wait.UntilAsync(() =>
            Wait.Holds(generatedModule.PowerState, Is.EqualTo(ERDM_PowerState.FULL_OFF))
            && Wait.Holds(module.PowerState, Is.EqualTo(ERDM_PowerState.FULL_OFF)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(generatedModule.PowerState, Is.EqualTo(ERDM_PowerState.FULL_OFF));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.FULL_OFF));
        }
    }

    /// <summary>A device that only tells its power state: known after it refused the first SET.</summary>
    [Test, Retry(3)]
    public async Task TestRemoteDeviceThatOnlyTellsItsState()
    {
        generated?.Dispose();
        generated = null;
        using var readOnly = new ReadOnlyPowerStateMockDevice(DEVCIE_UID);
        while (!readOnly.IsInitialized)
            await Task.Delay(100);
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized || !mockDevice.AllDataPulled)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<PowerStateModule>().Single();
        Assert.That(module.IsSettable, Is.True, "nothing refused yet");
        int raised = 0;
        module.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PowerStateModule.IsSettable))
                Interlocked.Increment(ref raised);
        };
        Assert.That(await module.SetPowerState(ERDM_PowerState.SHUTDOWN), Is.False);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.IsSettable, Is.False);
            Assert.That(raised, Is.EqualTo(1));
            Assert.That(module.PowerState, Is.EqualTo(ERDM_PowerState.STANDBY), "the state of the device stays");
        }
    }

    sealed class ReadOnlyPowerStateModule() : AbstractSimpleEnumParameterIDModule<ERDM_PowerState>(ERDM_PowerState.STANDBY, "ReadOnlyPowerState", ERDM_Parameter.POWER_STATE, ERDM_CommandClass.GET)
    {
        public override string DisplayName => "Power State";
    }

    class ReadOnlyPowerStateMockDevice(UID uid) : MockGeneratedDevice1(uid, new IModule[] { new ReadOnlyPowerStateModule() });

    class PowerStateModuleMockDevice : MockGeneratedDevice1
    {
        public PowerStateModuleMockDevice(UID uid) : base(uid, new IModule[] { new PowerStateModule(ERDM_PowerState.NORMAL) })
        {
        }
    }
}