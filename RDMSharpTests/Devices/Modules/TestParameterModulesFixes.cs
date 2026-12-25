using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Text;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// What the standards require of single parameter modules (E1.20, E1.33, E1.37-5) where the modules did not do it before.
/// Invented data only, manufacturer 0x7CC0.
/// </summary>
public class TestParameterModulesFixes
{
    private const ushort MANUFACTURER = 0x7CC0;
    private static readonly UID CONTROLLER_UID = new UID(0x7CC1, 0x0001);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>E1.20 10.6.3 / 10.5.1: a device without a footprint answers 0xFFFF as its address and refuses a SET.</summary>
    [Test]
    public void TestStartAddressWithoutFootprint()
    {
        var uid = new UID(MANUFACTURER, 0x0001);
        using var generated = new NoFootprintDevice(uid);
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS, Array.Empty<byte>()));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.ParameterData, Is.EqualTo(new byte[] { 0xFF, 0xFF }));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS,
            PayloadTestTools.SetRequestData(ERDM_Parameter.DMX_START_ADDRESS, (ushort)5), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_INFO, Array.Empty<byte>()));
        var info = (RDMDeviceInfo)response!.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Dmx512Footprint, Is.Zero);
            Assert.That(info.Dmx512StartAddress, Is.EqualTo(ushort.MaxValue));
        }
    }

    [Test]
    public void TestStartAddressSetterRefusesInvalidValues()
    {
        var module = new DMX_StartAddressModule(1);
        Assert.Throws<ArgumentNullException>(() => module.DMXAddress = null);
        Assert.Throws<ArgumentOutOfRangeException>(() => module.DMXAddress = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => module.DMXAddress = 513);
    }

    /// <summary>E1.20 10.2.2: no proxied devices is an empty list; PROXIED_DEVICES has no SET.</summary>
    [Test]
    public void TestProxiedDevicesEmptyAndSet()
    {
        var uid = new UID(MANUFACTURER, 0x0002);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new ProxiedDevicesModule());
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.PROXIED_DEVICES, Array.Empty<byte>()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Is.Empty);
        }

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.PROXIED_DEVICES, new byte[6], ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS));
    }

    /// <summary>E1.20 10.2.2: a list that changed between two pages starts again with the first page.</summary>
    [Test]
    public void TestProxiedDevicesPagesStartAgainWhenTheListChanges()
    {
        var uid = new UID(MANUFACTURER, 0x0003);
        var module = new ProxiedDevicesModule();
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, module);
        var uids = Enumerable.Range(1, 50).Select(i => new UID(0x7CC2, (uint)i)).ToArray();
        module.AddProxiedDevices(uids);

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.PROXIED_DEVICES, Array.Empty<byte>()));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK_OVERFLOW));
        Assert.That(response.ParameterData, Has.Length.EqualTo(38 * 6));

        module.AddProxiedDevices(new UID(0x7CC2, 1000));
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.PROXIED_DEVICES, Array.Empty<byte>()));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK_OVERFLOW), "the first page of the new list");
        Assert.That(((RDMProxiedDevices)response.Value).Devices.First(), Is.EqualTo(uids[0]));
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.PROXIED_DEVICES, Array.Empty<byte>()));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(13 * 6));
        }
    }

    /// <summary>E1.20 10.11.2: after a reset the device answers discovery again.</summary>
    [Test]
    public async Task TestResetClearsTheMute()
    {
        var uid = new UID(MANUFACTURER, 0x0004);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new ResetDeviceModule());
        generated.ProcessRequestMessage_Internal(new RDMMessage()
        {
            Command = ERDM_Command.DISCOVERY_COMMAND,
            Parameter = ERDM_Parameter.DISC_MUTE,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            SubDevice = SubDevice.Root,
        });
        Assert.That(generated.DiscoveryMuted, Is.True);

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.RESET_DEVICE,
            PayloadTestTools.SetRequestData(ERDM_Parameter.RESET_DEVICE, ERDM_ResetType.Warm), ERDM_Command.SET_COMMAND));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        await Wait.UntilAsync(() => !generated.DiscoveryMuted);
        Assert.That(generated.DiscoveryMuted, Is.False);
    }

    /// <summary>E1.20 10.10.1: the time set by a controller is the time of the device from then on.</summary>
    [Test]
    public void TestRealTimeClockSetSticks()
    {
        var uid = new UID(MANUFACTURER, 0x0005);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new RealTimeClockModule());
        var set = new RDMRealTimeClock(new DateTime(2020, 5, 6, 7, 8, 9));
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.REAL_TIME_CLOCK,
            PayloadTestTools.SetRequestData(ERDM_Parameter.REAL_TIME_CLOCK, set), ERDM_Command.SET_COMMAND));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.REAL_TIME_CLOCK, Array.Empty<byte>()));
        var clock = (RDMRealTimeClock)response!.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(clock.Year, Is.EqualTo(2020));
            Assert.That(clock.Month, Is.EqualTo(5));
            Assert.That(clock.Day, Is.EqualTo(6));
            Assert.That(clock.Hour, Is.EqualTo(7));
        }
    }

    /// <summary>E1.37-5 4.10: a tag has up to 32 bytes UTF-8; a full list is BUFFER_FULL.</summary>
    [Test]
    public void TestTagsLengthAndBufferFull()
    {
        var uid = new UID(MANUFACTURER, 0x0006);
        var tags = new TagsModule(2);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, tags);
        Assert.That(tags.MaxTags, Is.EqualTo(2));

        RDMMessage? add(string tag) => generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.ADD_TAG,
            Encoding.UTF8.GetBytes(tag), ERDM_Command.SET_COMMAND));

        Assert.That(add(new string('\u00E4', 16))!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "32 bytes");
        Assert.That(add("stage left")!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(add("stage left")!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "already there");
        Assert.That(add("truss")!.NackReason, Is.EqualTo(ERDM_NackReason.BUFFER_FULL));
    }

    [Test]
    public void TestTagWithMoreThan32BytesIsRefused()
    {
        var uid = new UID(MANUFACTURER, 0x0007);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new TagsModule());
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.ADD_TAG,
            Encoding.UTF8.GetBytes(new string('\u00E4', 17)), ERDM_Command.SET_COMMAND));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
    }

    /// <summary>E1.20 10.3.5: the device describes its own status ids.</summary>
    [Test]
    public void TestStatusIdDescription()
    {
        var uid = new UID(MANUFACTURER, 0x0008);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root,
            new StatusMessagesModule(new Dictionary<ushort, string> { [0x8001] = "Lamp too hot" }));
        Assert.That((ERDM_Parameter[])generated.GetAllParameterValues()[ERDM_Parameter.SUPPORTED_PARAMETERS], Does.Contain(ERDM_Parameter.STATUS_ID_DESCRIPTION));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.STATUS_ID_DESCRIPTION, new byte[] { 0x80, 0x01 }));
        Assert.That(response!.Value, Is.EqualTo("Lamp too hot"));
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.STATUS_ID_DESCRIPTION, new byte[] { 0x80, 0x02 }));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
    }

    [Test]
    public void TestDisplayInvertCurrentValue()
    {
        var module = new DisplayInvertModule(ERDM_DisplayInvert.ON);
        Assert.That(module.CurrentValue, Is.EqualTo(module.DisplayInvert));
    }

    /// <summary>E1.20 10.6.4: personalities are numbered from 1 without gaps.</summary>
    [Test]
    public void TestPersonalityIdsAreConsecutive()
    {
        var one = new GeneratedPersonality(1, "one", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"));
        var three = new GeneratedPersonality(3, "three", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"));
        Assert.Throws<ArgumentException>(() => new DMX_PersonalityModule(1, one, three));
        Assert.Throws<ArgumentException>(() => new DMX_PersonalityModule(1));
        Assert.DoesNotThrow(() => new DMX_PersonalityModule(1, one));
    }

    /// <summary>E1.37-5 4.9: a slot count above 65534 is reported as 65534.</summary>
    [Test]
    public void TestNscSlotCountIsLimited()
    {
        var uid = new UID(MANUFACTURER, 0x0009);
        var module = new CommsStatusNscModule();
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, module);
        module.CountPacket(70000, 0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Status.MostRecentSlotCount, Is.EqualTo(CommsStatusNscModule.MaxSlotCount));
            Assert.That(module.Status.MaximumSlotCount, Is.EqualTo(CommsStatusNscModule.MaxSlotCount));
        }
    }

    /// <summary>E1.33 10.5.4: an unknown static configuration type is INVALID_STATIC_CONFIG_TYPE.</summary>
    [Test]
    public void TestComponentScopeInvalidStaticConfigType()
    {
        var uid = new UID(MANUFACTURER, 0x000A);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root,
            new ComponentScopeModule(new GetSetComponentScope(1, "stage", staticBroker: null, staticBrokerPort: 0)));
        var data = PayloadTestTools.SetRequestData(ERDM_Parameter.COMPONENT_SCOPE, new GetSetComponentScope(1, "stage", staticBroker: null, staticBrokerPort: 0));
        data[2 + 63] = 0x07; // the static configuration type after the slot and the 63 bytes of the scope
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.COMPONENT_SCOPE, data, ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.INVALID_STATIC_CONFIG_TYPE));
    }

    [Test]
    public void TestIdentifyTimeoutReleasesTheIdentifyModuleOnDispose()
    {
        var uid = new UID(MANUFACTURER, 0x000B);
        var identify = new IdentifyDeviceModule();
        var timeout = new IdentifyTimeoutModule(1);
        var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, identify, timeout);
        generated.Dispose();
        Assert.DoesNotThrow(() => identify.Identify = true);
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

    /// <summary>A device without DMX slots: no personality.</summary>
    private sealed class NoFootprintDevice : AbstractMockGeneratedDevice
    {
        public override EManufacturer ManufacturerID => (EManufacturer)UID.ManufacturerID;
        public override ushort DeviceModelID => 51;
        public override ERDM_ProductCategoryCoarse ProductCategoryCoarse => ERDM_ProductCategoryCoarse.CONTROL;
        public override ERDM_ProductCategoryFine ProductCategoryFine => ERDM_ProductCategoryFine.DATA_CONVERSION;
        public override bool SupportQueued => true;

        public NoFootprintDevice(UID uid) : base(uid, Array.Empty<IRDMDevice>(), new IModule[] {
            new DeviceLabelModule("No Footprint"),
            new ManufacturerLabelModule("Spec Test Manufacturer"),
            new DeviceModelDescriptionModule("No Footprint Model"),
            new SoftwareVersionModule(1, "Spec Test Software"),
            new DMX_StartAddressModule(1) })
        {
        }

        protected override void OnDispose()
        {
        }
    }
}
