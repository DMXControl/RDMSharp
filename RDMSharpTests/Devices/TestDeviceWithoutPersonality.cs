using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.Devices;

/// <summary>
/// A device without DMX512 footprint (e.g. a DMX splitter): no personality, no start address, no slots. DEVICE_INFO has footprint 0
/// and start address 0xFFFF; the personality is 1 of 1 (the define allows 1-255 only), as splitters answer. It is answered and read like
/// any other device.
/// Invented data only: manufacturer 0x7FF4 is the ESTA prototyping range.
/// </summary>
public class TestDeviceWithoutPersonality
{
    private const ushort PROTOTYPE_MANUFACTURER = 0x7FF4;
    private static readonly UID CONTROLLER_UID = new UID(0x1fff, 0x00000002);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private sealed class SplitterMockDevice : AbstractMockGeneratedDevice
    {
        public override EManufacturer ManufacturerID => (EManufacturer)UID.ManufacturerID;
        public override ushort DeviceModelID => 0x0051;
        public override ERDM_ProductCategoryCoarse ProductCategoryCoarse => ERDM_ProductCategoryCoarse.DATA;
        public override ERDM_ProductCategoryFine ProductCategoryFine => ERDM_ProductCategoryFine.DATA_DISTRIBUTION;
        public override bool SupportQueued => false;

        public SplitterMockDevice(UID uid) : base(uid, SubDevice.Root, new IModule[]
        {
            new DeviceLabelModule("Splitter"),
            new ManufacturerLabelModule("Prototype"),
            new DeviceModelDescriptionModule("6-way Splitter"),
            new SoftwareVersionModule(0x00010203, "1.2.3"),
        })
        {
        }
        protected override void OnDispose()
        {
        }
    }

    [Test]
    public async Task GeneratedDeviceAnswersDeviceInfo()
    {
        var uid = new UID(PROTOTYPE_MANUFACTURER, 0x00000001);
        using var generated = new SplitterMockDevice(uid);
        await Wait.UntilAsync(() => generated.IsInitialized);

        var response = generated.ProcessRequestMessage_Internal(new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            Parameter = ERDM_Parameter.DEVICE_INFO,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            SubDevice = SubDevice.Root,
        });

        Assert.That(response, Is.Not.Null, "an answer");
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), $"NACK {response.NackReason}");
        var info = (RDMDeviceInfo)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.DeviceModelId, Is.EqualTo(0x0051));
            Assert.That(info.SoftwareVersionId, Is.EqualTo(0x00010203));
            Assert.That(info.Dmx512Footprint, Is.Zero);
            Assert.That(info.Dmx512CurrentPersonality, Is.EqualTo(1));
            Assert.That(info.Dmx512NumberOfPersonalities, Is.EqualTo(1));
            Assert.That(info.Dmx512StartAddress ?? 0xFFFF, Is.EqualTo(0xFFFF));
            Assert.That(info.SensorCount, Is.Zero);
        }
    }

    [Test, MaxTime(60000)]
    public async Task RemoteDeviceIsReadCompletely()
    {
        var uid = new UID(PROTOTYPE_MANUFACTURER, 0x00000002);
        using var generated = new SplitterMockDevice(uid);
        await Wait.UntilAsync(() => generated.IsInitialized);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.IsInitialized && remote.AllDataPulled, 20000);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote.IsInitialized, Is.True);
            Assert.That(remote.AllDataPulled, Is.True);
            Assert.That(remote.DeviceInfo?.DeviceModelId, Is.EqualTo(0x0051));
            Assert.That(remote.DeviceInfo?.Dmx512Footprint, Is.Zero);
            Assert.That(remote.GetAllParameterValues().Keys, Has.None.AnyOf(ERDM_Parameter.DMX_PERSONALITY, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Parameter.SLOT_INFO));
            Assert.That(remote.Slots ?? new Dictionary<ushort, Slot>(), Is.Empty, "no slots");
            Assert.That(remote.Modules.OfType<DeviceLabelModule>().SingleOrDefault()?.DeviceLabel, Is.EqualTo("Splitter"));
            Assert.That(remote.GetAllParameterValues()[ERDM_Parameter.SOFTWARE_VERSION_LABEL], Is.EqualTo("1.2.3"));
        }
    }

    /// <summary>What splitters answer: personality 1 of 1, 1 of 0 (start address 0x0000), and 0 of 0, outside of the define.</summary>
    [TestCase("0100005108010001020300000101ffff000000", 1, 1, 0xFFFF)]
    [TestCase("01000051080100010203000001000000000000", 1, 0, 0x0000)]
    [TestCase("0100005108010001020300000000ffff000000", 0, 0, 0xFFFF)]
    public void DeviceInfoOfDevicesWithoutFootprintIsParsed(string hex, int personality, int personalities, int startAddress)
    {
        var info = PayloadTestTools.ParseGetResponse<RDMDeviceInfo>(ERDM_Parameter.DEVICE_INFO, Convert.FromHexString(hex));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Dmx512Footprint, Is.Zero);
            Assert.That(info.Dmx512CurrentPersonality ?? 0, Is.EqualTo(personality));
            Assert.That(info.Dmx512NumberOfPersonalities, Is.EqualTo(personalities));
            Assert.That(info.Dmx512StartAddress ?? 0xFFFF, Is.EqualTo(startAddress));
        }
    }
}
