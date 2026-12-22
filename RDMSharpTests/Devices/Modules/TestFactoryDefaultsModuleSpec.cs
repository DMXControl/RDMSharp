using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>FACTORY_DEFAULTS (E1.20 10.5.6): GET tells whether the device is at its defaults, SET with no data reverts to them.</summary>
public class TestFactoryDefaultsModuleSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B98, 0x0001);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test]
    public async Task TestModuleWithoutADevice()
    {
        var module = new FactoryDefaultsModule();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.FactoryDefaults, Is.False);
            Assert.That(await module.SetFactoryDefaults(), Is.False, "nothing to set");
        }
    }

    [Test]
    public void TestGetAndSet()
    {
        var uid = new UID(0x7B98, 0x0010);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new FactoryDefaultsModule());
        var module = generated.Modules.OfType<FactoryDefaultsModule>().Single();

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Command.GET_COMMAND, Array.Empty<byte>()));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.False);

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Command.SET_COMMAND, Array.Empty<byte>()));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ParameterData, Is.Empty);
            Assert.That(module.FactoryDefaults, Is.True);
        }

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Command.GET_COMMAND, Array.Empty<byte>()));
        Assert.That(response!.Value, Is.True);

        // a user setting takes the device away from its defaults
        generated.DMXAddress = 42;
        Assert.That(module.FactoryDefaults, Is.False);
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Command.GET_COMMAND, Array.Empty<byte>()));
        Assert.That(response!.Value, Is.False);
    }

    /// <summary>The start address and the personality are user settings: SET FACTORY_DEFAULTS sets them back to the ones the device was built with.</summary>
    [Test]
    public async Task TestStartAddressAndPersonalityAreReverted()
    {
        var uid = new UID(0x7B98, 0x0020);
        var twoChannels = new GeneratedPersonality(2, "2CH", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"), new Slot(1, ERDM_SlotCategory.INTENSITY, "Dimmer 2"));
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new DMX_PersonalityModule(1, ModuleSpecTestDevice.OneChannel, twoChannels), new FactoryDefaultsModule());
        var address = generated.Modules.OfType<DMX_StartAddressModule>().Single();
        var personality = generated.Modules.OfType<DMX_PersonalityModule>().Single();

        address.DMXAddress = 100;
        Assert.That(await personality.SetPersonality(2), Is.True);
        Assert.That(generated.Modules.OfType<FactoryDefaultsModule>().Single().FactoryDefaults, Is.False);

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Command.SET_COMMAND, Array.Empty<byte>()));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(address.DMXAddress, Is.EqualTo(1));
            Assert.That(personality.CurrentPersonalityId, Is.EqualTo(1));
            Assert.That(generated.TryGetParameterValue(ERDM_Parameter.DMX_START_ADDRESS, out object storedAddress), Is.True);
            Assert.That(storedAddress, Is.EqualTo((ushort)1));
            Assert.That(generated.Modules.OfType<FactoryDefaultsModule>().Single().FactoryDefaults, Is.True);
        }
    }

    [Test]
    public void TestSetWithDataIsAFormatError()
    {
        var uid = new UID(0x7B98, 0x0011);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new FactoryDefaultsModule());
        var module = generated.Modules.OfType<FactoryDefaultsModule>().Single();

        // raw bytes: the SET of FACTORY_DEFAULTS has no Parameter Data, a payload can not be built from the define
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Command.SET_COMMAND, new byte[] { 0x01 }));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(module.FactoryDefaults, Is.False, "a NACK changes nothing");
        }
    }

#if DEBUG
    [Test]
    public void TestFaultOfTheDeviceIsAHardwareFault()
    {
        var uid = new UID(0x7B98, 0x0012);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new FactoryDefaultsModule());
        var message = request(uid, ERDM_Command.SET_COMMAND, Array.Empty<byte>());
        // the controller the debug build of the module fails for
        message.SourceUID = new UID(0xeeee, 0xf0f0f0f0);
        var response = generated.ProcessRequestMessage_Internal(message);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(generated.Modules.OfType<FactoryDefaultsModule>().Single().FactoryDefaults, Is.False);
        }
    }
#endif

    [Test, MaxTime(90000)]
    public async Task TestRemoteSetThatTheDeviceRefuses()
    {
        var uid = new UID(0x7B99, 0x0013);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new RefusingFactoryDefaultsModule());
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<FactoryDefaultsModule>().Single();
        Assert.That(module.DisplayName, Is.EqualTo("Factory Defaults"));
        Assert.That(await module.SetFactoryDefaults(), Is.False, "the device answers with a NACK");
        Assert.That(module.FactoryDefaults, Is.False);
    }

    private static RDMMessage request(UID uid, ERDM_Command command, byte[] data)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.FACTORY_DEFAULTS,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };

    /// <summary>Has FACTORY_DEFAULTS (not at its defaults) and answers its SET with WRITE_PROTECT.</summary>
    private sealed class RefusingFactoryDefaultsModule : AbstractParameterIDModule
    {
        public RefusingFactoryDefaultsModule() : base("SpecRefusingFactoryDefaults", ERDM_Parameter.FACTORY_DEFAULTS)
        {
        }

        public override string DisplayName => "Refusing Factory Defaults";

        protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
            => device.setParameterValue(ERDM_Parameter.FACTORY_DEFAULTS, false);

        public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
            => parameter == ERDM_Parameter.FACTORY_DEFAULTS && command == ERDM_Command.SET_COMMAND;

        protected override RDMMessage handleRequest(RDMMessage message) => new RDMMessage(ERDM_NackReason.WRITE_PROTECT)
        {
            SourceUID = message.DestUID,
            DestUID = message.SourceUID,
            Command = ERDM_Command.SET_COMMAND_RESPONSE,
            Parameter = message.Parameter,
        };
    }
}
