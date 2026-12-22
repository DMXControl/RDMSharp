using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>DMX_PERSONALITY and DMX_PERSONALITY_DESCRIPTION (E1.20 10.6.1/10.6.2) of a generated and of a remote device.</summary>
public class TestDMX_PersonalityModuleSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B90, 0x0001);

    private static readonly GeneratedPersonality[] PERSONALITIES = new[] {
        new GeneratedPersonality(1, "1CH", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer")),
        new GeneratedPersonality(2, "2CH", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"), new Slot(1, ERDM_SlotCategory.STROBE, "Strobe")),
        new GeneratedPersonality(3, "3CH", new Slot(0, ERDM_SlotCategory.COLOR_ADD_RED, "Red"), new Slot(1, ERDM_SlotCategory.COLOR_ADD_GREEN, "Green"), new Slot(2, ERDM_SlotCategory.COLOR_ADD_BLUE, "Blue")) };

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test]
    public void TestModuleWithoutADevice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DMX_PersonalityModule(4, PERSONALITIES), "the first personality must be one of them");

        var module = new DMX_PersonalityModule(2, PERSONALITIES);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.DisplayName, Is.EqualTo("DMX Personality"));
            Assert.That(module.DmxPersonality, Is.Null);
            Assert.That(module.CurrentPersonalityId, Is.Null);
            Assert.That(module.PersonalityDesriptions, Is.Empty);
            Assert.That(module.PersonalitiesCount, Is.EqualTo(3));
            Assert.That(module.Personalities, Has.Count.EqualTo(3));
            Assert.That(module.IsUsable, Is.False);
            Assert.That(module.IsSettable, Is.False);
        }
    }

    [Test]
    public void TestGeneratedDevice()
    {
        var uid = new UID(0x7B90, 0x0010);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new DMX_PersonalityModule(2, PERSONALITIES));
        var module = generated.Modules.OfType<DMX_PersonalityModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.CurrentPersonalityId, Is.EqualTo(2));
            Assert.That(module.PersonalityCount, Is.EqualTo(3));
            Assert.That(module.DmxPersonality, Is.EqualTo(new RDMDMXPersonality(2, 3)));
            Assert.That(module.PersonalityDesriptions.Select(d => d.Description), Is.EquivalentTo(new[] { "1CH", "2CH", "3CH" }));
            Assert.That(module.IsUsable, Is.True);
            Assert.That(module.IsSettable, Is.True, "more than one personality");
        }

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY, Array.Empty<byte>()));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Value, Is.EqualTo(new RDMDMXPersonality(2, 3)), "current personality and count (E1.20 10.6.1)");

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, PayloadTestTools.GetRequestData(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, (byte)3)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMDMXPersonalityDescription(3, 3, "3CH")), "footprint and description (E1.20 10.6.2)");

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, PayloadTestTools.GetRequestData(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, (byte)4)));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "no personality 4");
    }

    [Test]
    public async Task TestSetPersonality()
    {
        var uid = new UID(0x7B90, 0x0011);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new DMX_PersonalityModule(1, PERSONALITIES));
        var module = generated.Modules.OfType<DMX_PersonalityModule>().Single();

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY, PayloadTestTools.SetRequestData(ERDM_Parameter.DMX_PERSONALITY, (byte)3), ERDM_Command.SET_COMMAND));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ParameterData, Is.Empty);
            Assert.That(module.CurrentPersonality.ID, Is.EqualTo(3));
            Assert.That(generated.DeviceInfo.Dmx512CurrentPersonality, Is.EqualTo(3), "DEVICE_INFO follows the personality");
            Assert.That(generated.DeviceInfo.Dmx512Footprint, Is.EqualTo(3));
        }

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY, PayloadTestTools.SetRequestData(ERDM_Parameter.DMX_PERSONALITY, (byte)4), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "no personality 4");
        // raw bytes: personality 0 is outside the range of the define, it can not be built from it
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY, new byte[] { 0x00 }, ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "personalities are numbered from 1 (E1.20 10.6.1)");
        Assert.That(module.CurrentPersonality.ID, Is.EqualTo(3), "a NACK changes nothing");

        // raw bytes: a SET without the personality can not be built from the define
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY, Array.Empty<byte>(), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));

        await Assert.ThatAsync(() => module.SetPersonality(9), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void TestOnePersonalityIsNotSettable()
    {
        var uid = new UID(0x7B90, 0x0012);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root);
        var module = generated.Modules.OfType<DMX_PersonalityModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.IsUsable, Is.True);
            Assert.That(module.IsSettable, Is.False);
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteDevice()
    {
        var uid = new UID(0x7B91, 0x0013);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new DMX_PersonalityModule(1, PERSONALITIES));
        var generatedModule = generated.Modules.OfType<DMX_PersonalityModule>().Single();
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<DMX_PersonalityModule>().Single();
        await Wait.UntilAsync(() => module.PersonalityDesriptions.Count == 3 && module.CurrentPersonality is not null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.CurrentPersonalityId, Is.EqualTo(1));
            Assert.That(module.PersonalityCount, Is.EqualTo(3));
            Assert.That(module.IsUsable, Is.True);
            Assert.That(module.IsSettable, Is.True);
            Assert.That(module.Personalities, Is.Not.Empty);
        }

        await Assert.ThatAsync(() => module.SetPersonality(4), Throws.TypeOf<ArgumentOutOfRangeException>(), "the device has no personality 4");

        Assert.That(await module.SetPersonality(3), Is.True);
        Assert.That(generatedModule.CurrentPersonality.ID, Is.EqualTo(3));
        await Wait.UntilAsync(() => module.CurrentPersonality?.ID == 3 && module.CurrentPersonalityId == 3);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.CurrentPersonalityId, Is.EqualTo(3));
            Assert.That(module.CurrentPersonality.ID, Is.EqualTo(3));
            Assert.That(module.CurrentPersonality.SlotCount, Is.EqualTo(3));
        }
    }

    private static RDMMessage request(UID uid, ERDM_Parameter parameter, byte[] data, ERDM_Command command = ERDM_Command.GET_COMMAND)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
}
