using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// What a controller does with a device beyond reading it: record and reset sensors, name an endpoint, ask for the binding of a
/// responder; and the parameters SUB_DEVICE_STATUS_REPORT_THRESHOLD, METADATA_PARAMETER_VERSION and METADATA_JSON_URL.
/// </summary>
public class TestControllerSideModules
{
    // every test has a manufacturer of its own: a device model (with its parameters) is kept per manufacturer, model and software
    private static readonly UID CONTROLLER_UID = new UID(0x7A12, 0x0001);
    private static readonly ERDM_Parameter VENDOR_PARAMETER = (ERDM_Parameter)0x8001;
    private const string JSON_URL = "https://example.com/defines/device.json";

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test, MaxTime(90000)]
    public async Task TestRecordAndResetSensorsFromTheController()
    {
        var uid = new UID(0x7A21, 0x0611);
        using var generated = new MockGeneratedDevice1(uid);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<SensorsModule>().Single();
        Assert.That(module.CanRecord, Is.True);

        ((MockGeneratedSensor)generated.Sensors[0]).UpdateValue(4000);
        Assert.That(await module.RecordSensors(0), Is.True);
        Assert.That(generated.Sensors[0].RecordedValue, Is.EqualTo(4000));
        Assert.That(generated.Sensors[1].RecordedValue, Is.Zero, "only the sensor that was asked for");
        await Wait.UntilAsync(() => remote.Sensors.TryGetValue(0, out var s) && s.RecordedValue == 4000);

        ((MockGeneratedSensor)generated.Sensors[0]).UpdateValue(3500);
        Assert.That(generated.Sensors[0].HighestValue, Is.EqualTo(4000));
        Assert.That(await module.ResetSensors(), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated.Sensors[0].HighestValue, Is.EqualTo(3500));
            Assert.That(generated.Sensors[0].LowestValue, Is.EqualTo(3500));
            Assert.That(generated.Sensors[0].RecordedValue, Is.EqualTo(3500));
            Assert.That(generated.Sensors[1].RecordedValue, Is.EqualTo(generated.Sensors[1].PresentValue), "all sensors");
        }
        await Wait.UntilAsync(() => remote.Sensors.TryGetValue(0, out var s) && s.HighestValue == 3500);
    }

    [Test, MaxTime(90000)]
    public async Task TestEndpointLabelAndBindingFromTheController()
    {
        var uid = new UID(0x7A22, 0x0612);
        var responder = new UID(0x123456789ABC);
        var binding = new UID(0xABCDEF123456);
        var endpoints = new[] { new TestEndpoint(1), new TestEndpoint(2) };
        endpoints[1].SetBinding(responder, 5, binding);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] {
            new EndpointsModule(1, new Dictionary<byte, string> { { 1, "Policy" } }, new Dictionary<byte, string> { { 1, "Timing" } }, endpoints) });
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 2);

        var endpoint = (RemoteEndpoint)module.Endpoints.Single(e => e.EndpointId == 1);
        Assert.That(await endpoint.SetLabel("Stage Left"), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoints[0].Lable, Is.EqualTo("Stage Left"));
            Assert.That(endpoint.Lable, Is.EqualTo("Stage Left"));
        }

        var fields = await ((RemoteEndpoint)module.Endpoints.Single(e => e.EndpointId == 2)).GetBindingControlFields(responder);
        Assert.That(fields, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fields!.EndpointId, Is.EqualTo(2));
            Assert.That(fields.UID, Is.EqualTo(responder));
            Assert.That(fields.ControlField, Is.EqualTo(5));
            Assert.That(fields.BindingUID, Is.EqualTo(binding));
        }
    }

    [Test]
    public void TestGeneratedAnswersTheMetadataParameterVersion()
    {
        var uid = new UID(0x7A23, 0x0613);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { new MetadataParameterVersionModule(new RDMMetadataParameterVersion(VENDOR_PARAMETER, 3)) });
        var module = generated.Modules.OfType<MetadataParameterVersionModule>().Single();
        Assert.That(module.DisplayName, Is.EqualTo("Metadata Parameter Version"));
        Assert.That(module.Versions[VENDOR_PARAMETER], Is.EqualTo(3));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.METADATA_PARAMETER_VERSION, Tools.ValueToData((ushort)VENDOR_PARAMETER)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMMetadataParameterVersion(VENDOR_PARAMETER, 3)));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.METADATA_PARAMETER_VERSION, Tools.ValueToData((ushort)0x8002)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON), "a parameter without a version");
    }

    [Test]
    public void TestMetadataParameterVersionOnlyOfManufacturerParameters()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MetadataParameterVersionModule(new RDMMetadataParameterVersion(ERDM_Parameter.DEVICE_LABEL, 1)));
        Assert.Throws<ArgumentException>(() => new MetadataParameterVersionModule(
            new RDMMetadataParameterVersion(VENDOR_PARAMETER, 1), new RDMMetadataParameterVersion(VENDOR_PARAMETER, 2)));
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteAsksForTheMetadataParameterVersion()
    {
        var uid = new UID(0x7A24, 0x0614);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { new MetadataParameterVersionModule(new RDMMetadataParameterVersion(VENDOR_PARAMETER, 7)) });
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<MetadataParameterVersionModule>().Single();
        Assert.That(await module.RequestVersion(VENDOR_PARAMETER), Is.EqualTo(7));
        Assert.That(module.Versions[VENDOR_PARAMETER], Is.EqualTo(7));
    }

    [Test, MaxTime(90000)]
    public async Task TestMetadataJsonUrl()
    {
        var uid = new UID(0x7A25, 0x0615);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { new MetadataJsonUrlModule(JSON_URL) });
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.METADATA_JSON_URL));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(JSON_URL));
        Assert.Throws<ArgumentException>(() => new MetadataJsonUrlModule(" "));

        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<MetadataJsonUrlModule>().Single();
        Assert.That(module.DisplayName, Is.EqualTo("Metadata JSON URL"));
        await Wait.UntilAsync(() => module.MetadataJsonUrl == JSON_URL);
    }

    [Test]
    public void TestSubDeviceReportsFromItsThreshold()
    {
        var uid = new UID(0x7A26, 0x0616);
        var threshold = new SubDeviceStatusReportThresholdModule();
        var status = new StatusMessagesModule();
        using var generated = new ThresholdSubDevice(uid, new SubDevice(1), status, threshold);
        status.AddStatusMessage(new RDMStatusMessage(1, ERDM_Status.ADVISORY, ERDM_StatusMessage.OVERTEMP, 1));
        status.AddStatusMessage(new RDMStatusMessage(1, ERDM_Status.WARNING, ERDM_StatusMessage.OVERTEMP, 2));
        status.AddStatusMessage(new RDMStatusMessage(1, ERDM_Status.ERROR, ERDM_StatusMessage.OVERTEMP, 3));
        Assert.That(threshold.DisplayName, Is.EqualTo("Sub-Device Status Report Threshold"));
        Assert.That(threshold.Threshold, Is.EqualTo(ERDM_Status.ADVISORY));
        Assert.That(reported(generated), Is.EqualTo(new short[] { 1, 2, 3 }));

        threshold.Threshold = ERDM_Status.WARNING;
        Assert.That(reported(generated), Is.EqualTo(new short[] { 2, 3 }));

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD,
            new[] { (byte)ERDM_Status.ERROR }, ERDM_Command.SET_COMMAND, new SubDevice(1)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(threshold.Threshold, Is.EqualTo(ERDM_Status.ERROR));
        Assert.That(reported(generated), Is.EqualTo(new short[] { 3 }));

        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD, subDevice: new SubDevice(1)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Value, Is.EqualTo(ERDM_Status.ERROR));

        threshold.Threshold = ERDM_Status.ADVISORY;
        Assert.That(reported(generated), Is.EqualTo(new short[] { 1, 2, 3 }), "the messages are kept, the threshold only hides them");
    }

    private static short[] reported(AbstractGeneratedRDMDevice device)
        => ((RDMStatusMessage[])device.GetAllParameterValues()[ERDM_Parameter.STATUS_MESSAGES]).Select(m => m.DataValue1).OrderBy(v => v).ToArray();

    private static RDMMessage request(UID uid, ERDM_Parameter parameter, byte[]? data = null, ERDM_Command command = ERDM_Command.GET_COMMAND, SubDevice? subDevice = null)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = subDevice ?? SubDevice.Root,
            ParameterData = data ?? Array.Empty<byte>(),
        };

    private sealed class TestEndpoint : Endpoint
    {
        public TestEndpoint(ushort endpointId) : base(endpointId, ERDM_EndpointType.VIRTUAL)
        {
            Mode = ERDM_EndpointMode.OUTPUT;
            Lable = $"Endpoint {endpointId}";
            Universe = 1;
            RDMTraffic = true;
            Timing = 1;
        }
        public void SetBinding(UID uid, ushort controlField, UID bindingUid) => SetBindingControlField(uid, controlField, bindingUid);
    }

    private sealed class ThresholdSubDevice : MockGeneratedDeviceWithSubDevice1
    {
        public ThresholdSubDevice(UID uid, SubDevice subDevice, params IModule[] modules) : base(uid, subDevice, new IModule[] {
            new DeviceLabelModule("Threshold Sub Device"),
            new ManufacturerLabelModule("Dummy Manufacturer"),
            new DeviceModelDescriptionModule("Threshold Sub Device"),
            new SoftwareVersionModule(1, "Dummy Software"),
            new DMX_StartAddressModule(1),
            new DMX_PersonalityModule(1, new GeneratedPersonality(1, "1CH", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"))),
            new SlotsModule() }.Concat(modules).ToArray())
        {
        }
        public override bool SupportQueued => true;
    }
}
