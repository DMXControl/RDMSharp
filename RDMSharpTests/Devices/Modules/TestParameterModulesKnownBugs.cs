using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// What the standards require of sensors, status messages, factory defaults and DEVICE_INFO_OFFSTAGE, where the device once did not
/// do it.
/// </summary>
public class TestParameterModulesKnownBugs
{
    private static readonly UID CONTROLLER_UID = new UID(0x7BB0, 0x0001);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>E1.20 10.7.2: a SET of SENSOR_VALUE resets the sensor, a GET afterwards still answers its values.</summary>
    [Test]
    public void TestSensorValueIsAnsweredAfterAResetThatChangesNothing()
    {
        var uid = new UID(0x7BB0, 0x0010);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(new ModuleSpecTestSensor(0, 50)));
        var reset = request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.SetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)0), ERDM_Command.SET_COMMAND);
        Assert.That(generated.ProcessRequestMessage_Internal(reset)!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(generated.ProcessRequestMessage_Internal(reset)!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "reset again, nothing changes");

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)0)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMSensorValue(0, 50, 50, 50, 50)));
    }

    /// <summary>E1.20 10.7.2: a SET of a sensor the device does not have is a NACK and changes nothing.</summary>
    [Test]
    public void TestSensorValueIsAnsweredAfterAResetOfAnUnknownSensor()
    {
        var uid = new UID(0x7BB0, 0x0011);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(new ModuleSpecTestSensor(0, 50)));
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.SetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)7), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)0)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMSensorValue(0, 50, 50, 50, 0)));
    }

    /// <summary>E1.20: a parameter the device does not support (RECORD_SENSORS without a recording sensor) is answered with UNKNOWN_PID.</summary>
    [Test]
    public void TestRecordSensorsWithoutARecordingSensorIsUnknown()
    {
        var uid = new UID(0x7BB0, 0x0012);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(new ModuleSpecTestSensor(0, 50, recorded: false)));
        Assert.That((ERDM_Parameter[])generated.GetAllParameterValues()[ERDM_Parameter.SUPPORTED_PARAMETERS], Does.Not.Contain(ERDM_Parameter.RECORD_SENSORS));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.RECORD_SENSORS, PayloadTestTools.SetRequestData(ERDM_Parameter.RECORD_SENSORS, (byte)0), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.UNKNOWN_PID));
    }

    /// <summary>E1.37-5 4.18/4.19: SENSOR_UNIT_CUSTOM and SENSOR_TYPE_CUSTOM are asked for by the unit or type (0x80-0xFF).</summary>
    [Test]
    public void TestCustomUnitAndTypeByTheirDefine()
    {
        var uid = new UID(0x7BB0, 0x0013);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(
            new ModuleSpecTestSensor(0, 10, unit: (ERDM_SensorUnit)0x80, customUnit: new RDMSensorUnitCustomDefine(0x80, "Spec Unit")),
            new ModuleSpecTestSensor(1, 10, type: (ERDM_SensorType)0x81, customType: new RDMSensorTypeCustomDefine(0x81, "Spec Type"))));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_UNIT_CUSTOM, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_UNIT_CUSTOM, (byte)0x80)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMSensorUnitCustomDefine(0x80, "Spec Unit")));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_TYPE_CUSTOM, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_TYPE_CUSTOM, (byte)0x81)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMSensorTypeCustomDefine(0x81, "Spec Type")));
    }

    /// <summary>The module of a remote device shows the sensors of the device.</summary>
    [Test, MaxTime(90000)]
    public async Task TestRemoteModuleHasTheSensors()
    {
        var uid = new UID(0x7BB1, 0x0014);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(new ModuleSpecTestSensor(0, 50), new ModuleSpecTestSensor(1, 60)));
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        await Wait.UntilAsync(() => remote.Sensors.Count == 2);
        var module = remote.Modules.OfType<SensorsModule>().Single();
        await Wait.UntilAsync(() => module.Sensors.Count == 2);
        Assert.That(module.Sensors.Keys, Is.EquivalentTo(new byte[] { 0, 1 }));
    }

    /// <summary>E1.20 10.3.2: STATUS_NONE returns no status messages (Table 10-1).</summary>
    [Test]
    public void TestStatusNoneReturnsNoMessages()
    {
        var uid = new UID(0x7BB0, 0x0015);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        generated.Modules.OfType<StatusMessagesModule>().Single().AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERCURRENT, 3));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.STATUS_MESSAGES, PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_MESSAGES, ERDM_Status.NONE)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.ParameterData, Is.Empty);
    }

    /// <summary>E1.20 10.3.2: delivered status messages are cleared from the queue, the next request does not send them again.</summary>
    [Test]
    public void TestDeliveredMessagesAreNotSentAgain()
    {
        var uid = new UID(0x7BB0, 0x0016);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        generated.Modules.OfType<StatusMessagesModule>().Single().AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERCURRENT, 3));
        var get = request(uid, ERDM_Parameter.STATUS_MESSAGES, PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_MESSAGES, ERDM_Status.ADVISORY));

        Assert.That(generated.ProcessRequestMessage_Internal(get)!.ParameterData, Is.Not.Empty);
        var response = generated.ProcessRequestMessage_Internal(get);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.ParameterData, Is.Empty, "the message was delivered");
    }

    /// <summary>E1.20 10.3.4: CLEAR_STATUS_ID flushes the queue; the value the device keeps for STATUS_MESSAGES is empty afterwards.</summary>
    [Test]
    public void TestClearStatusIdPublishesTheEmptyQueue()
    {
        var uid = new UID(0x7BB0, 0x0017);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        generated.Modules.OfType<StatusMessagesModule>().Single().AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERCURRENT, 3));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.CLEAR_STATUS_ID, Array.Empty<byte>(), ERDM_Command.SET_COMMAND));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That((RDMStatusMessage[])generated.GetAllParameterValues()[ERDM_Parameter.STATUS_MESSAGES], Is.Empty);
    }

    /// <summary>E1.20 10.3.4: CLEAR_STATUS_ID is SET only, a GET is UNSUPPORTED_COMMAND_CLASS.</summary>
    [Test]
    public void TestGetClearStatusIdIsUnsupported()
    {
        var uid = new UID(0x7BB0, 0x0018);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.CLEAR_STATUS_ID, Array.Empty<byte>()));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS));
    }

    /// <summary>E1.20 10.5.6: SET FACTORY_DEFAULTS reverts the user settings (here the DMX start address it was built with).</summary>
    [Test]
    public void TestFactoryDefaultsRevertTheSettings()
    {
        var uid = new UID(0x7BB0, 0x0019);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new FactoryDefaultsModule());
        generated.DMXAddress = 100;

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.FACTORY_DEFAULTS, Array.Empty<byte>(), ERDM_Command.SET_COMMAND));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated.DMXAddress, Is.EqualTo(1), "the address the device was built with");
            Assert.That(generated.Modules.OfType<FactoryDefaultsModule>().Single().FactoryDefaults, Is.True);
        }
    }

    /// <summary>E1.20 10.3.5: SUB_DEVICE_STATUS_REPORT_THRESHOLD is a parameter of sub-devices (0x0001-0xFFF0), not of the root.</summary>
    [Test]
    public void TestThresholdIsNotAnsweredOnTheRoot()
    {
        var uid = new UID(0x7BB0, 0x001A);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule(), new SubDeviceStatusReportThresholdModule());
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD, Array.Empty<byte>()));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
    }

    /// <summary>
    /// E1.20 10.3.2/10.3.5: STATUS_MESSAGES is asked of the root and reports the messages of its sub-devices (with their sub-device ID),
    /// a sub-device only from its threshold on.
    /// </summary>
    [Test]
    public void TestRootReportsSubDeviceMessagesFromTheThreshold()
    {
        var uid = new UID(0x7BB0, 0x001B);
        var sub = new ModuleSpecTestDevice(uid, new SubDevice(1), new StatusMessagesModule(), new SubDeviceStatusReportThresholdModule(ERDM_Status.ERROR));
        using var root = new ModuleSpecTestRoot(uid, new IRDMDevice[] { sub }, new StatusMessagesModule());
        var subMessages = sub.Modules.OfType<StatusMessagesModule>().Single();
        subMessages.AddStatusMessage(new RDMStatusMessage(1, ERDM_Status.WARNING, ERDM_StatusMessage.OVERTEMP, 1));
        subMessages.AddStatusMessage(new RDMStatusMessage(1, ERDM_Status.ERROR, ERDM_StatusMessage.OVERTEMP, 2));

        var response = root.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.STATUS_MESSAGES, PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_MESSAGES, ERDM_Status.ADVISORY)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.ParameterData, Is.Not.Empty);
        var messages = (RDMStatusMessage[])response.Value;
        Assert.That(messages.Select(m => (m.SubDeviceId, m.DataValue1)), Is.EqualTo(new[] { ((ushort)1, (short)2) }), "only the error of sub-device 1");
    }

    /// <summary>E1.37-5 4.17: a sub-device that is not supported is NACKed with SUB_DEVICE_OUT_OF_RANGE.</summary>
    [Test]
    public void TestOffstageOfAnUnknownSubDevice()
    {
        var uid = new UID(0x7BB0, 0x001C);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new DeviceInfoOffstageModule());
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DEVICE_INFO_OFFSTAGE,
            PayloadTestTools.GetRequestData(ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new GetDeviceInfoOffstageRequest(1, 5, 1))));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE));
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
