using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>CONTROLLER_FLAG_SUPPORT, QUEUED_MESSAGE_SENSOR_SUBSCRIBE, PACKED_PID_SUB and PACKED_PID_INDEX (E1.20-2025).</summary>
public class TestPackedPidAndControllerFlagModules
{
    private const ushort SUBDEVICES = 4;
    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.PACKED_PID_SUB, 451);
    private static readonly UID DEVICE_UID = new UID(123 + (ushort)ERDM_Parameter.PACKED_PID_SUB, 452);

    private MockGeneratedDeviceWithSubDeviceMaster1? generated;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new MockGeneratedDeviceWithSubDeviceMaster1(DEVICE_UID, SUBDEVICES,
            new PackedPidModule(), new ControllerFlagSupportModule(unicode: true, hiResAckTimer: false), new QueuedMessageSensorSubscribeModule(0));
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
    public void TestDisplayNames()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new PackedPidModule().DisplayName, Is.EqualTo("Packed PIDs"));
            Assert.That(new ControllerFlagSupportModule(false, false).DisplayName, Is.EqualTo("Controller Flag Support"));
            Assert.That(new QueuedMessageSensorSubscribeModule().DisplayName, Is.EqualTo("Queued Message Sensor Subscribe"));
            Assert.That(new PackedPidModule(sub: false).SupportedParameters, Is.EqualTo(new[] { ERDM_Parameter.PACKED_PID_INDEX }));
            Assert.That(() => new PackedPidModule(false, false), Throws.ArgumentException);
            Assert.That(PackedPidModule.IsPackable(ERDM_Parameter.PACKED_PID_SUB), Is.False);
            Assert.That(PackedPidModule.IsPackable(ERDM_Parameter.DMX_START_ADDRESS), Is.True);
        }
    }

    [Test]
    public void TestGetPackedSub()
    {
        var answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_SUB,
            new GetPackedPidSubRequest((ushort)ERDM_Parameter.DMX_START_ADDRESS, 0, 1, GetPackedPidSubRequest.ALL_SUBDEVICES).ToPayloadData());
        Assert.That(answer.Value, Is.TypeOf<RDMPackedPidSub>());
        var packed = (RDMPackedPidSub)answer.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(packed.Entries.Select(e => e.SubDevice), Is.EqualTo(new ushort[] { 1, 2, 3, 4 }));
            Assert.That(packed.Entries.Select(e => e.ParameterData), Is.All.EqualTo(new byte[] { 0x00, 0x01 }));
        }

        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_SUB,
            new GetPackedPidSubRequest((ushort)ERDM_Parameter.DMX_START_ADDRESS, 0, 0, 2).ToPayloadData());
        Assert.That(((RDMPackedPidSub)answer.Value).Entries.Select(e => e.SubDevice), Is.EqualTo(new ushort[] { 0, 1 }), "from the root on, two");

        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_SUB,
            new GetPackedPidSubRequest((ushort)ERDM_Parameter.PACKED_PID_INDEX, 0, 1, 1).ToPayloadData());
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.NR_PACKING_NOT_SUPPORTED), "not packable (E1.20-2025 10.4.7)");
    }

    [Test]
    public void TestSetPackedSub()
    {
        var set = new RDMPackedPidSub((ushort)ERDM_Parameter.DMX_START_ADDRESS, 0,
            new RDMPackedPidSubEntry(2, new byte[] { 0x00, 0x0A }), new RDMPackedPidSubEntry(3, new byte[] { 0x00, 0x14 }));
        var answer = request(ERDM_Command.SET_COMMAND, ERDM_Parameter.PACKED_PID_SUB, set.ToPayloadData());
        Assert.That(answer.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        var subs = generated!.SubDevices.OfType<AbstractGeneratedRDMDevice>().ToDictionary(d => d.Subdevice.ID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(subs[2].DeviceInfo.Dmx512StartAddress, Is.EqualTo(10));
            Assert.That(subs[3].DeviceInfo.Dmx512StartAddress, Is.EqualTo(20));
            Assert.That(subs[1].DeviceInfo.Dmx512StartAddress, Is.EqualTo(1));
        }

        set = new RDMPackedPidSub((ushort)ERDM_Parameter.DMX_START_ADDRESS, 0, new RDMPackedPidSubEntry(9, new byte[] { 0x00, 0x0A }));
        answer = request(ERDM_Command.SET_COMMAND, ERDM_Parameter.PACKED_PID_SUB, set.ToPayloadData());
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION), "an entry fails: the whole list is refused (E1.20-2025 10.4.7)");
    }

    /// <summary>
    /// E1.20-2025 10.4.7: an entry the device refuses only when it is set (its own range) still leaves every entry undone, also the ones
    /// set before it.
    /// </summary>
    [Test]
    public void TestSetPackedSubRefusedLateIsTakenBack()
    {
        var subs = generated!.SubDevices.OfType<AbstractGeneratedRDMDevice>().ToDictionary(d => d.Subdevice.ID);
        var set = new RDMPackedPidSub((ushort)ERDM_Parameter.DMX_START_ADDRESS, 0,
            new RDMPackedPidSubEntry(2, new byte[] { 0x00, 0x0A }), new RDMPackedPidSubEntry(3, new byte[] { 0x02, 0x58 }));
        var answer = request(ERDM_Command.SET_COMMAND, ERDM_Parameter.PACKED_PID_SUB, set.ToPayloadData());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.NR_ERROR_IN_PACKED_LIST_TRANSACTION), "600 is no start address");
            Assert.That(subs[2].DeviceInfo.Dmx512StartAddress, Is.EqualTo(1), "the first entry is taken back");
            Assert.That(subs[3].DeviceInfo.Dmx512StartAddress, Is.EqualTo(1));
        }
    }

    [Test]
    public void TestGetPackedIndex()
    {
        var answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_INDEX,
            new GetPackedPidIndexRequest((ushort)ERDM_Parameter.SENSOR_DEFINITION, 0, GetPackedPidIndexRequest.ALL_DATA).ToPayloadData());
        Assert.That(answer.Value, Is.TypeOf<RDMPackedPidIndex>());
        var packed = (RDMPackedPidIndex)answer.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(packed.FirstItem, Is.Zero);
            Assert.That(packed.Entries, Has.Length.EqualTo(1), "one sensor: the index after it ends the entries");
            Assert.That(packed.Entries[0][0], Is.Zero, "sensor 0");
        }

        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_INDEX,
            new GetPackedPidIndexRequest((ushort)ERDM_Parameter.DEVICE_LABEL, 0, 1).ToPayloadData());
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.NR_PACKING_NOT_SUPPORTED), "no index (E1.20-2025 10.4.8)");
    }

    /// <summary>A sensor number is one byte: item 256 is no sensor (not sensor 0 again).</summary>
    [Test]
    public void TestGetPackedIndexWiderThanTheIndexField()
    {
        var answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.PACKED_PID_INDEX,
            new GetPackedPidIndexRequest((ushort)ERDM_Parameter.SENSOR_DEFINITION, 256, 1).ToPayloadData());
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
    }

    [Test]
    public void TestGetControllerFlagsAndSubscribedSensors()
    {
        var answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, Array.Empty<byte>());
        Assert.That(answer.Value, Is.TypeOf<RDMControllerFlagSupport>());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(((RDMControllerFlagSupport)answer.Value).Unicode, Is.True);
            Assert.That(((RDMControllerFlagSupport)answer.Value).HiResAckTimer, Is.False);
        }
        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE, Array.Empty<byte>());
        Assert.That(answer.Value, Is.EqualTo(new byte[] { 0 }));
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVICE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var flags = mockDevice.Modules.OfType<ControllerFlagSupportModule>().Single();
        await Wait.UntilAsync(() => flags.Flags is not null);
        Assert.That(flags.Flags!.Unicode, Is.True);
        var subscribe = mockDevice.Modules.OfType<QueuedMessageSensorSubscribeModule>().Single();
        await Wait.UntilAsync(() => subscribe.Sensors.Length == 1);
        Assert.That(subscribe.Sensors, Is.EqualTo(new byte[] { 0 }));

        var packed = mockDevice.Modules.OfType<PackedPidModule>().Single();
        var addresses = await packed.GetSubDevices(ERDM_Parameter.DMX_START_ADDRESS);
        Assert.That(addresses, Is.Not.Null);
        Assert.That(addresses!.Entries.Select(e => e.SubDevice), Is.EqualTo(new ushort[] { 1, 2, 3, 4 }));
        Assert.That(packed.Parse(ERDM_Parameter.DMX_START_ADDRESS, addresses.Entries[0].ParameterData), Is.EqualTo((ushort)1));

        Assert.That(await packed.SetSubDevices(ERDM_Parameter.DMX_START_ADDRESS, 0,
            new RDMPackedPidSubEntry(1, new byte[] { 0x00, 0x21 }), new RDMPackedPidSubEntry(4, new byte[] { 0x00, 0x42 })), Is.True);
        addresses = await packed.GetSubDevices(ERDM_Parameter.DMX_START_ADDRESS, 0, 1, 4);
        Assert.That(addresses!.Entries.Select(e => packed.Parse(ERDM_Parameter.DMX_START_ADDRESS, e.ParameterData)), Is.EqualTo(new object[] { (ushort)33, (ushort)1, (ushort)1, (ushort)66 }));

        var sensors = await packed.GetIndices(ERDM_Parameter.SENSOR_VALUE, 0);
        Assert.That(sensors, Is.Not.Null);
        Assert.That(packed.Parse(ERDM_Parameter.SENSOR_VALUE, sensors!.Entries[0]), Is.TypeOf<RDMSensorValue>());
    }

    private RDMMessage request(ERDM_Command command, ERDM_Parameter parameter, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVICE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }
}
