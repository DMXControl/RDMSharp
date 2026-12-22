using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>DMX_PERSONALITY_ID (E1.37-5 4.16) and DEVICE_INFO_OFFSTAGE (E1.37-5 4.17) of a generated and of a remote device.</summary>
public class TestPersonalityIdAndOffstageSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7BA0, 0x0001);

    private static readonly GeneratedPersonality[] PERSONALITIES = new[] {
        new GeneratedPersonality(1, "Dimmer", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer")),
        new GeneratedPersonality(2, "RGB", new Slot(0, ERDM_SlotCategory.COLOR_ADD_RED, "Red"), new Slot(1, ERDM_SlotCategory.COLOR_ADD_GREEN, "Green"), new Slot(2, ERDM_SlotCategory.COLOR_ADD_BLUE, "Blue")),
        new GeneratedPersonality(3, "Master", new Slot(0, ERDM_SlotCategory.INTENSITY_MASTER, "Master"), new Slot(1, ERDM_SlotCategory.INTENSITY, "Dimmer")) };

    private static readonly RDMPersonalityId[] IDS = new[] {
        new RDMPersonalityId(1, 0x0010, 0x0001), new RDMPersonalityId(2, 0x0020, 0x0003), new RDMPersonalityId(3, 0x0030, 0x0000) };

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static ModuleSpecTestDevice createDevice(UID uid)
        => new ModuleSpecTestDevice(uid, SubDevice.Root, new DMX_PersonalityModule(2, PERSONALITIES), new DMXPersonalityIdModule(IDS), new DeviceInfoOffstageModule());

    [Test]
    public async Task TestModulesWithoutADevice()
    {
        var ids = new DMXPersonalityIdModule(IDS);
        var offstage = new DeviceInfoOffstageModule();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ids.Ids, Is.EqualTo(IDS), "the IDs given");
            Assert.That(new DMXPersonalityIdModule((RDMPersonalityId[])null!).Ids, Is.Empty);
            Assert.That(ids.PersonalityName(1), Is.Null);
            Assert.That(offstage.PersonalityName(1), Is.Null);
            Assert.That(offstage.PersonalityCount, Is.Zero);
            Assert.That(await offstage.Request(1), Is.Null);
            Assert.That(offstage.Infos, Is.Empty);
        }
    }

    [Test]
    public void TestGetPersonalityId()
    {
        var uid = new UID(0x7BA0, 0x0010);
        using var generated = createDevice(uid);
        var module = generated.Modules.OfType<DMXPersonalityIdModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Ids, Is.EqualTo(IDS));
            Assert.That(module.PersonalityName(2), Is.EqualTo("RGB"));
            Assert.That(module.PersonalityName(7), Is.Null);
        }

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY_ID, PayloadTestTools.GetRequestData(ERDM_Parameter.DMX_PERSONALITY_ID, (byte)2)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMPersonalityId(2, 0x0020, 0x0003)), "the personality number and its major and minor ID");

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY_ID, PayloadTestTools.GetRequestData(ERDM_Parameter.DMX_PERSONALITY_ID, (byte)4)));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "no personality 4");

        // raw bytes: a GET without the personality can not be built from the define
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_PERSONALITY_ID, Array.Empty<byte>()));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
    }

    [Test]
    public void TestGetOffstage()
    {
        var uid = new UID(0x7BA0, 0x0011);
        using var generated = createDevice(uid);
        generated.DMXAddress = 100;

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_INFO_OFFSTAGE,
            PayloadTestTools.GetRequestData(ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new GetDeviceInfoOffstageRequest(1, 0, 0))));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        var answer = (GetDeviceInfoOffstageResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(answer.RootPersonality, Is.EqualTo(1));
            Assert.That(answer.SubDeviceRequested, Is.Zero);
            Assert.That(answer.SubDevicePersonalityRequested, Is.Zero, "0x00 for the root (E1.37-5 4.17)");
            Assert.That(answer.DeviceInfo.Dmx512CurrentPersonality, Is.EqualTo(1));
            Assert.That(answer.DeviceInfo.Dmx512Footprint, Is.EqualTo(1));
            Assert.That(answer.DeviceInfo.Dmx512NumberOfPersonalities, Is.EqualTo(3));
            Assert.That(answer.DeviceInfo.Dmx512StartAddress, Is.EqualTo(100));
            Assert.That(answer.DeviceInfo.DeviceModelId, Is.EqualTo(generated.DeviceInfo.DeviceModelId));
            Assert.That(generated.DeviceInfo.Dmx512CurrentPersonality, Is.EqualTo(2), "the device stays in its personality");
        }

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_INFO_OFFSTAGE,
            PayloadTestTools.GetRequestData(ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new GetDeviceInfoOffstageRequest(4, 0, 0))));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "a personality the device does not have");

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_INFO_OFFSTAGE,
            PayloadTestTools.GetRequestData(ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new GetDeviceInfoOffstageRequest(1, 0, 2))));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON), "for the root the sub-device personality is 0x00");

        // raw bytes: a request of 3 bytes can not be built from the define
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new byte[] { 0x01, 0x00, 0x00 }));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
    }

    [Test]
    public async Task TestGeneratedModuleReadsItsOwnPersonalities()
    {
        var uid = new UID(0x7BA0, 0x0012);
        using var generated = createDevice(uid);
        var module = generated.Modules.OfType<DeviceInfoOffstageModule>().Single();
        var changed = new List<string?>();
        module.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.PersonalityCount, Is.EqualTo(3));
            Assert.That(module.PersonalityName(2), Is.EqualTo("RGB"));
            Assert.That(module.PersonalityName(9), Is.Null);
        }

        var info = await module.Request(2);
        Assert.That(info, Is.Not.Null);
        Assert.That(info!.Dmx512Footprint, Is.EqualTo(3));
        Assert.That(await module.Request(9), Is.Null);
        Assert.That(module.Infos.Keys, Is.EquivalentTo(new byte[] { 2 }));

        // DEVICE_INFO changes with the personality
        await generated.Modules.OfType<DMX_PersonalityModule>().Single().SetPersonality(1);
        Assert.That(changed, Does.Contain(nameof(DeviceInfoOffstageModule.Infos)).And.Contain(nameof(DeviceInfoOffstageModule.PersonalityCount)));
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteDevice()
    {
        var uid = new UID(0x7BA1, 0x0013);
        using var generated = createDevice(uid);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);

        var ids = remote.Modules.OfType<DMXPersonalityIdModule>().Single();
        await Wait.UntilAsync(() => ids.Ids.Count == 3);
        Assert.That(ids.Ids, Is.EqualTo(IDS));
        await Wait.UntilAsync(() => ids.PersonalityName(3) is not null);
        Assert.That(ids.PersonalityName(3), Is.EqualTo("Master"));

        var offstage = remote.Modules.OfType<DeviceInfoOffstageModule>().Single();
        Assert.That(offstage.PersonalityCount, Is.EqualTo(3));
        Assert.That(offstage.PersonalityName(1), Is.EqualTo("Dimmer"));
        var info = await offstage.Request(1);
        Assert.That(info, Is.Not.Null);
        Assert.That(info!.Dmx512Footprint, Is.EqualTo(1));
        Assert.That(await offstage.Request(4), Is.Null, "the device answers a personality it does not have with a NACK");
        Assert.That(offstage.Infos.Keys, Is.EquivalentTo(new byte[] { 1 }));
    }

    private static RDMMessage request(UID uid, ERDM_Parameter parameter, byte[] data)
        => new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
}
