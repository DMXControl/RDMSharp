using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// SENSOR_DEFINITION, SENSOR_VALUE and RECORD_SENSORS (E1.20 10.7) and the custom sensor types and units (E1.37-5 4.18/4.19):
/// what the generated device answers and what a controller does with the module of a remote device.
/// </summary>
public class TestSensorsModuleSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B80, 0x0001);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test]
    public void TestConstructorChecksTheSensors()
    {
        Assert.Throws<ArgumentNullException>(() => new SensorsModule((Sensor[])null!));
        Assert.Throws<ArgumentException>(() => new SensorsModule());
        Assert.Throws<ArgumentException>(() => new SensorsModule(new ModuleSpecTestSensor(1, 10), new ModuleSpecTestSensor(1, 20)), "a sensor number twice");
    }

    [Test]
    public void TestSupportedParametersFollowTheSensors()
    {
        var plain = new SensorsModule(new ModuleSpecTestSensor(0, 10, recorded: false));
        Assert.That(plain.SupportedParameters, Is.EquivalentTo(new[] { ERDM_Parameter.SENSOR_DEFINITION, ERDM_Parameter.SENSOR_VALUE }),
            "RECORD_SENSORS only with a sensor that keeps a recorded value");

        var custom = new SensorsModule(
            new ModuleSpecTestSensor(0, 10, unit: (ERDM_SensorUnit)0x80, customUnit: new RDMSensorUnitCustomDefine(0x80, "Spec Unit")),
            new ModuleSpecTestSensor(1, 10, type: (ERDM_SensorType)0x81, customType: new RDMSensorTypeCustomDefine(0x81, "Spec Type")));
        Assert.That(custom.SupportedParameters, Is.EquivalentTo(new[] {
            ERDM_Parameter.SENSOR_DEFINITION, ERDM_Parameter.SENSOR_VALUE, ERDM_Parameter.RECORD_SENSORS,
            ERDM_Parameter.SENSOR_UNIT_CUSTOM, ERDM_Parameter.SENSOR_TYPE_CUSTOM }));
    }

    [Test]
    public async Task TestControllerCallsWithoutARemoteDevice()
    {
        var module = new SensorsModule(new ModuleSpecTestSensor(0, 10));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.DisplayName, Is.EqualTo("Sensors"));
            Assert.That(module.CanRecord, Is.False);
            Assert.That(await module.RecordSensors(), Is.False);
            Assert.That(await module.ResetSensors(0), Is.False);
            Assert.That(module.Sensors.Keys, Is.EquivalentTo(new byte[] { 0 }));
        }
    }

    [Test]
    public void TestCustomUnitAndTypeAreListedByTheDevice()
    {
        var uid = new UID(0x7B80, 0x0010);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(
            new ModuleSpecTestSensor(0, 10, unit: (ERDM_SensorUnit)0x80, customUnit: new RDMSensorUnitCustomDefine(0x80, "Spec Unit")),
            new ModuleSpecTestSensor(1, 10, type: (ERDM_SensorType)0x81, customType: new RDMSensorTypeCustomDefine(0x81, "Spec Type"))));
        var supported = (ERDM_Parameter[])generated.GetAllParameterValues()[ERDM_Parameter.SUPPORTED_PARAMETERS];
        Assert.That(supported, Does.Contain(ERDM_Parameter.SENSOR_UNIT_CUSTOM).And.Contain(ERDM_Parameter.SENSOR_TYPE_CUSTOM));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_DEFINITION, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_DEFINITION, (byte)0)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(((RDMSensorDefinition)response.Value).Unit, Is.EqualTo((ERDM_SensorUnit)0x80));
    }

    [Test]
    public void TestSensorValueRequests()
    {
        var uid = new UID(0x7B80, 0x0011);
        var sensor = new ModuleSpecTestSensor(0, 50);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(sensor, new ModuleSpecTestSensor(1, 60)));

        sensor.Update(70);
        sensor.Update(40);
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)0)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMSensorValue(0, 40, 40, 70, 0)));

        // 0xFF is the all call: E1.20 10.7.2 forbids it with a GET
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, SensorsModule.AllSensors)));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "GET of all sensors");

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)7)));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "a sensor the device does not have");

        // raw bytes: a GET without the sensor number can not be built from the define
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, Array.Empty<byte>()));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR), "no sensor number");
    }

    [Test]
    public void TestResetOfOneSensorKeepsTheOthers()
    {
        var uid = new UID(0x7B80, 0x0012);
        var first = new ModuleSpecTestSensor(0, 50);
        var second = new ModuleSpecTestSensor(1, 60);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(first, second));
        first.Update(90);
        first.Update(30);
        second.Update(80);

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.SetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)0), ERDM_Command.SET_COMMAND));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Value, Is.EqualTo(new RDMSensorValue(0, 30, 30, 30, 30)), "lowest, highest and recorded value are the present value");
            Assert.That(second.HighestValue, Is.EqualTo(80), "the other sensor is not reset");
        }

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)1)));
        Assert.That(response!.Value, Is.EqualTo(new RDMSensorValue(1, 80, 60, 80, 0)));
    }

    [Test]
    public void TestRecordSensors()
    {
        var uid = new UID(0x7B80, 0x0013);
        var recording = new ModuleSpecTestSensor(0, 50);
        var notRecording = new ModuleSpecTestSensor(1, 60, recorded: false);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(recording, notRecording));
        recording.Update(55);
        notRecording.Update(65);

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.RECORD_SENSORS, PayloadTestTools.SetRequestData(ERDM_Parameter.RECORD_SENSORS, SensorsModule.AllSensors), ERDM_Command.SET_COMMAND));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ParameterData, Is.Empty, "the response has no data");
            Assert.That(recording.RecordedValue, Is.EqualTo(55));
            Assert.That(notRecording.RecordedValue, Is.Zero, "a sensor without recorded value support reports 0 (E1.20 10.7.2)");
        }

        // the recorded value is available with GET SENSOR_VALUE (E1.20 10.7.3)
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_VALUE, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_VALUE, (byte)0)));
        Assert.That(((RDMSensorValue)response!.Value).RecordedValue, Is.EqualTo(55));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.RECORD_SENSORS, PayloadTestTools.SetRequestData(ERDM_Parameter.RECORD_SENSORS, (byte)9), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "a sensor the device does not have");

        // raw bytes: a SET without the sensor number can not be built from the define
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.RECORD_SENSORS, Array.Empty<byte>(), ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR), "no sensor number");
    }

    [Test]
    public void TestChangedDefinitionIsAnswered()
    {
        var uid = new UID(0x7B80, 0x0014);
        var sensor = new ModuleSpecTestSensor(0, 50);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(sensor));
        var module = generated.Modules.OfType<SensorsModule>().Single();
        int changes = 0;
        module.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(SensorsModule.Sensors)) changes++; };

        var changed = new RDMSensorDefinition(0, ERDM_SensorType.VOLTAGE, ERDM_SensorUnit.VOLTS_DC, ERDM_UnitPrefix.MILLI, -10, 20, 1, 2, true, true, "Spec Sensor 0");
        sensor.UpdateDescription(changed);

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SENSOR_DEFINITION, PayloadTestTools.GetRequestData(ERDM_Parameter.SENSOR_DEFINITION, (byte)0)));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Value, Is.EqualTo(changed));
            Assert.That(changes, Is.GreaterThan(0));
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteCanNotRecordWithoutRecordSensors()
    {
        var uid = new UID(0x7B81, 0x0015);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(new ModuleSpecTestSensor(0, 50, recorded: false)));
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<SensorsModule>().Single();
        Assert.That(module.CanRecord, Is.False, "RECORD_SENSORS is not in the supported parameters");
        await Wait.UntilAsync(() => remote.Sensors.ContainsKey(0));
        Assert.That(remote.Sensors[0].PresentValue, Is.EqualTo(50));
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteResetOfOneSensorAndOfASensorTheDeviceDoesNotHave()
    {
        var uid = new UID(0x7B82, 0x0016);
        var sensor = new ModuleSpecTestSensor(0, 50);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new SensorsModule(sensor, new ModuleSpecTestSensor(1, 60)));
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<SensorsModule>().Single();
        Assert.That(module.CanRecord, Is.True);

        sensor.Update(90);
        sensor.Update(20);
        Assert.That(await module.ResetSensors(0), Is.True);
        Assert.That(sensor.HighestValue, Is.EqualTo(20));
        await Wait.UntilAsync(() => remote.Sensors.TryGetValue(0, out var s) && s.HighestValue == 20);
        Assert.That(remote.Sensors[0].HighestValue, Is.EqualTo(20));

        Assert.That(await module.ResetSensors(9), Is.False, "the device answers a sensor it does not have with a NACK");
        Assert.That(await module.RecordSensors(9), Is.False);
    }

    private static RDMMessage request(UID uid, ERDM_Parameter parameter, byte[] data, ERDM_Command command = ERDM_Command.GET_COMMAND, SubDevice? subDevice = null)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = subDevice ?? SubDevice.Root,
            ParameterData = data,
        };
}
