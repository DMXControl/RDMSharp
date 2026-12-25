using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// DMX_BLOCK_ADDRESS (E1.37-1): the footprint of all sub-devices and the address of the first one, if they follow each other; a SET
/// addresses them one after the other, a block that does not fit into 512 slots is rejected.
/// </summary>
public class TestDMXBlockAddressModule
{
    private const ushort SUBDEVICES = 4;
    private BlockMaster? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.DMX_BLOCK_ADDRESS, 431);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.DMX_BLOCK_ADDRESS, 432);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new BlockMaster(DEVCIE_UID, SUBDEVICES);
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private DMXBlockAddressModule block => generated!.Modules.OfType<DMXBlockAddressModule>().Single();
    private IEnumerable<ushort?> addresses => generated!.SubDevices.OfType<AbstractGeneratedRDMDevice>().Where(d => d.Subdevice != SubDevice.Root)
        .OrderBy(d => (ushort)d.Subdevice).Select(d => d.Modules.OfType<DMX_StartAddressModule>().Single().DMXAddress);

    [Test]
    public void TestGetNotConsecutive()
    {
        Assert.That(block.DisplayName, Is.EqualTo("DMX Block Address"));
        // all sub-devices start at 1
        var response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.Value, Is.EqualTo(new RDMDMXBlockAddress(SUBDEVICES, DMXBlockAddressModule.NotConsecutive)));
        Assert.That(block.BaseAddress, Is.Null);
    }

    [Test]
    public void TestSetAddressesOneAfterTheOther()
    {
        var response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.DMX_BLOCK_ADDRESS, (ushort)100));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(addresses, Is.EqualTo(new ushort?[] { 100, 101, 102, 103 }));
        response = request(ERDM_Command.GET_COMMAND, Array.Empty<byte>());
        Assert.That(response.Value, Is.EqualTo(new RDMDMXBlockAddress(SUBDEVICES, 100)));
        Assert.That(block.BaseAddress, Is.EqualTo(100));

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.DMX_BLOCK_ADDRESS, (ushort)510));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "510 + 4 slots does not fit");
        response = request(ERDM_Command.SET_COMMAND, new byte[] { 0x00, 0x00 }); // raw: the define does not let 0 be built
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        Assert.That(addresses, Is.EqualTo(new ushort?[] { 100, 101, 102, 103 }), "unchanged");
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<DMXBlockAddressModule>().Single();
        await Wait.UntilAsync(() => module.BlockAddress is not null);
        Assert.That(module.BlockAddress!.TotalSubDeviceFootprint, Is.EqualTo(SUBDEVICES));

        Assert.That(await module.SetBaseAddress(200), Is.True);
        await Wait.UntilAsync(() => module.BaseAddress == 200);
        Assert.That(addresses, Is.EqualTo(new ushort?[] { 200, 201, 202, 203 }));
    }

    private RDMMessage request(ERDM_Command command, byte[] data, ERDM_Parameter parameter = ERDM_Parameter.DMX_BLOCK_ADDRESS)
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

    /// <summary>A root device with sub-devices of one slot each.</summary>
    private sealed class BlockMaster : MockGeneratedDeviceWithSubDevice1
    {
        private static readonly GeneratedPersonality[] PERSONALITYS = new GeneratedPersonality[] {
            new GeneratedPersonality(1, "1CH", new Slot(0, ERDM_SlotCategory.INTENSITY_MASTER, "Master")) };

        public override bool SupportQueued => true;

        public BlockMaster(UID uid, ushort count) : base(uid, subDevices(uid, count), new IModule[] {
            new DeviceLabelModule("Block Master"),
            new ManufacturerLabelModule("Dummy Manufacturer"),
            new DeviceModelDescriptionModule("Block Master"),
            new SoftwareVersionModule(1, "Dummy Software"),
            new BootSoftwareVersionModule(1, "Dummy Software"),
            new DMX_StartAddressModule(1),
            new DMX_PersonalityModule(1, PERSONALITYS),
            new SlotsModule(),
            new DMXBlockAddressModule() })
        {
        }

        private static MockGeneratedDeviceWithSubDeviceSub1[] subDevices(UID uid, ushort count)
            => Enumerable.Range(1, count).Select(i => new MockGeneratedDeviceWithSubDeviceSub1(uid, (ushort)i)).ToArray();
    }
}
