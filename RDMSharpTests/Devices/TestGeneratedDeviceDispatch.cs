using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.RDM.Devices.Modules;

namespace RDMSharpTests.Devices;

/// <summary>
/// How a generated device dispatches requests: sub-devices and SUB_DEVICE_ALL_CALL (E1.20 9.2.2), the command class and the sub-device
/// range of the define, the value range of a SET without module, ACK_OVERFLOW (6.3.2) and the answer through <see cref="RDMSharp.RDMSharp.RequestReceived"/>.
/// </summary>
public class TestGeneratedDeviceDispatch
{
    private static readonly UID CONTROLLER_UID = new UID(0x7C00, 0x0001);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    private static RDMMessage request(UID uid, ERDM_Parameter parameter, ERDM_Command command, SubDevice subDevice, byte[]? data = null)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = subDevice,
            ParameterData = data ?? Array.Empty<byte>(),
        };

    private static byte[] address(ushort value) => PayloadTestTools.SetRequestData(ERDM_Parameter.DMX_START_ADDRESS, value);

    private static (ModuleSpecTestRoot Root, ModuleSpecTestDevice Sub1, ModuleSpecTestDevice Sub2) rootWithTwoSubDevices(UID uid)
    {
        var sub1 = new ModuleSpecTestDevice(uid, new SubDevice(1), new StatusMessagesModule());
        var sub2 = new ModuleSpecTestDevice(uid, new SubDevice(2), new StatusMessagesModule());
        var root = new ModuleSpecTestRoot(uid, new IRDMDevice[] { sub1, sub2 }, new StatusMessagesModule());
        return (root, sub1, sub2);
    }

    [Test]
    public void TestSetToAllSubDevicesChangesTheSubDevicesNotTheRoot()
    {
        var uid = new UID(0x7C00, 0x0010);
        var (root, sub1, sub2) = rootWithTwoSubDevices(uid);
        using var _ = root;
        var response = root.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.SET_COMMAND, SubDevice.Broadcast, address(42)));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Broadcast));
            Assert.That(sub1.DMXAddress, Is.EqualTo(42));
            Assert.That(sub2.DMXAddress, Is.EqualTo(42));
            Assert.That(root.DMXAddress, Is.EqualTo(1), "the root ignores a SET to all sub-devices");
        }
    }

    [Test]
    public void TestSetToAllSubDevicesOfTheBroadcastUidIsNotAnswered()
    {
        var uid = new UID(0x7C00, 0x0011);
        var (root, sub1, sub2) = rootWithTwoSubDevices(uid);
        using var _ = root;
        var broadcast = request(UID.Broadcast, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.SET_COMMAND, SubDevice.Broadcast, address(7));
        Assert.That(root.ProcessRequestMessage_Internal(broadcast), Is.Null);
        Assert.That(sub1.DMXAddress, Is.EqualTo(7));
        Assert.That(sub2.DMXAddress, Is.EqualTo(7));
    }

    [Test]
    public void TestAllCallWithoutSubDevicesIsNacked()
    {
        var uid = new UID(0x7C00, 0x0012);
        using var device = new ModuleSpecTestDevice(uid, SubDevice.Root);
        var response = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.SET_COMMAND, SubDevice.Broadcast, address(42)));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Broadcast));
            Assert.That(device.DMXAddress, Is.EqualTo(1));
        }
    }

    [Test]
    public void TestRequestsGoToTheAddressedSubDevice()
    {
        var uid = new UID(0x7C00, 0x0013);
        var (root, sub1, sub2) = rootWithTwoSubDevices(uid);
        using var _ = root;
        var response = root.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.SET_COMMAND, new SubDevice(2), address(99)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sub2.DMXAddress, Is.EqualTo(99));
            Assert.That(sub1.DMXAddress, Is.EqualTo(1));
            Assert.That(root.DMXAddress, Is.EqualTo(1));
        }
    }

    [Test]
    public void TestRequestReceivedAnswersOnceForRootAndSubDevices()
    {
        var uid = new UID(0x7C00, 0x0014);
        var (root, sub1, _) = rootWithTwoSubDevices(uid);
        using var __ = root;
        sub1.DMXAddress = 77;
        for (int i = 0; i < 20; i++)
        {
            Assert.That(RDMSharp.RDMSharp.Instance.RequestReceived(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.GET_COMMAND, new SubDevice(1)), out var response), Is.True);
            Assert.That(response.SubDevice, Is.EqualTo(new SubDevice(1)));
            Assert.That(response.Value, Is.EqualTo((ushort)77));

            Assert.That(RDMSharp.RDMSharp.Instance.RequestReceived(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.GET_COMMAND, SubDevice.Root), out response), Is.True);
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.Value, Is.EqualTo((ushort)1));
        }
    }

    [Test]
    public void TestRootOnlyParameterOfASubDeviceIsOutOfRange()
    {
        var uid = new UID(0x7C00, 0x0015);
        var (root, _, _) = rootWithTwoSubDevices(uid);
        using var __ = root;
        var response = root.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.STATUS_MESSAGES, ERDM_Command.GET_COMMAND, new SubDevice(1),
            PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_MESSAGES, ERDM_Status.ADVISORY)));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE));
    }

    [Test]
    public void TestSetOfAGetOnlyParameterIsUnsupportedCommandClass()
    {
        var uid = new UID(0x7C00, 0x0016);
        using var device = new ModuleSpecTestDevice(uid, SubDevice.Root);
        var before = device.DeviceInfo;
        var response = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_MODEL_DESCRIPTION, ERDM_Command.SET_COMMAND, SubDevice.Root,
            System.Text.Encoding.ASCII.GetBytes("Other")));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS));
        Assert.That(device.GetAllParameterValues()[ERDM_Parameter.DEVICE_MODEL_DESCRIPTION], Is.EqualTo("Spec Test Model"));
    }

    [TestCase((ushort)0)]
    [TestCase((ushort)513)]
    public void TestDmxStartAddressOutOfRangeIsNacked(ushort value)
    {
        var uid = new UID(0x7C00, (uint)(0x0020 + value));
        using var device = new ModuleSpecTestDevice(uid, SubDevice.Root);
        // raw bytes on purpose: the define does not let the parser build an address out of its range
        var response = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.SET_COMMAND, SubDevice.Root, Tools.ValueToData(value)));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        Assert.That(device.DMXAddress, Is.EqualTo(1));
    }

    [Test]
    public void TestDisplayInvertOnlyTheLabeledValues()
    {
        var uid = new UID(0x7C00, 0x0030);
        using var device = new ModuleSpecTestDevice(uid, SubDevice.Root, new DisplayInvertModule(ERDM_DisplayInvert.OFF));
        var response = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DISPLAY_INVERT, ERDM_Command.SET_COMMAND, SubDevice.Root, new byte[] { 7 }));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        response = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DISPLAY_INVERT, ERDM_Command.SET_COMMAND, SubDevice.Root, new byte[] { 2 }));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(device.Modules.OfType<DisplayInvertModule>().Single().DisplayInvert, Is.EqualTo(ERDM_DisplayInvert.AUTO));
    }

    [Test]
    public void TestAckOverflowIsEndedByAnotherRequest()
    {
        var uid = new UID(0x7C00, 0x0031);
        var slots = Enumerable.Range(0, 60).Select(i => new Slot((ushort)i, ERDM_SlotCategory.INTENSITY, $"Slot {i}")).ToArray();
        using var device = new ModuleSpecTestDevice(uid, SubDevice.Root, new DMX_PersonalityModule(1, new GeneratedPersonality(1, "60CH", slots)));

        var slotInfo = request(uid, ERDM_Parameter.SLOT_INFO, ERDM_Command.GET_COMMAND, SubDevice.Root);
        var first = device.ProcessRequestMessage_Internal(slotInfo);
        Assert.That(first!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK_OVERFLOW));

        // another PID: its own answer, not the rest of SLOT_INFO
        var other = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Command.GET_COMMAND, SubDevice.Root));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(other!.Parameter, Is.EqualTo(ERDM_Parameter.DMX_START_ADDRESS));
            Assert.That(other.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(other.Value, Is.EqualTo((ushort)1));
        }

        // SLOT_INFO starts again from its first part
        var again = device.ProcessRequestMessage_Internal(slotInfo);
        Assert.That(again!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK_OVERFLOW));
        Assert.That(again.ParameterData, Is.EqualTo(first.ParameterData));
        var rest = device.ProcessRequestMessage_Internal(slotInfo);
        Assert.That(rest!.Parameter, Is.EqualTo(ERDM_Parameter.SLOT_INFO));
        Assert.That(rest.ParameterData, Is.Not.EqualTo(first.ParameterData));
    }

    [Test]
    public void TestFactoryDefaultsRevertSimpleModules()
    {
        var uid = new UID(0x7C00, 0x0032);
        using var device = new ModuleSpecTestDevice(uid, SubDevice.Root, new FactoryDefaultsModule(), new DisplayInvertModule(ERDM_DisplayInvert.OFF), new DeviceHoursModule(10));
        Assert.That(device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DISPLAY_INVERT, ERDM_Command.SET_COMMAND, SubDevice.Root, new byte[] { 1 }))!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_LABEL, ERDM_Command.SET_COMMAND, SubDevice.Root, System.Text.Encoding.ASCII.GetBytes("Mine")))!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        device.Modules.OfType<DeviceHoursModule>().Single().DeviceHours = 20;
        Assert.That(device.Modules.OfType<FactoryDefaultsModule>().Single().FactoryDefaults, Is.False);

        var response = device.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.FACTORY_DEFAULTS, ERDM_Command.SET_COMMAND, SubDevice.Root));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(device.Modules.OfType<DisplayInvertModule>().Single().DisplayInvert, Is.EqualTo(ERDM_DisplayInvert.OFF));
            Assert.That(device.Modules.OfType<DeviceLabelModule>().Single().DeviceLabel, Is.EqualTo("Spec Test Device"));
            Assert.That(device.Modules.OfType<DeviceHoursModule>().Single().DeviceHours, Is.EqualTo(20), "a counter is no setting");
            Assert.That(device.Modules.OfType<FactoryDefaultsModule>().Single().FactoryDefaults, Is.True);
        }
    }
}
