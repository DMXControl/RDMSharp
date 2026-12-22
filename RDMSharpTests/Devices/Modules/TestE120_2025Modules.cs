using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// NACK_DESCRIPTION, ENUM_LABEL and SUPPORTED_PARAMETERS_ENHANCED (E1.20-2025). Invented data only: manufacturer 0x7FF0 is the ESTA
/// prototyping range, the PIDs, reasons and labels belong to no real product.
/// </summary>
public class TestE120_2025Modules
{
    private const ushort PROTOTYPE_MANUFACTURER = 0x7FF0;
    private static readonly ERDM_Parameter ENUM_PID = (ERDM_Parameter)0x9321;
    private static readonly ERDM_Parameter NACKED_PID = (ERDM_Parameter)0x9322;
    private const ushort LAMP_TOO_HOT = 0x8001;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.ENUM_LABEL, 431);
    private static readonly UID DEVICE_UID = new UID(PROTOTYPE_MANUFACTURER, 0x00000431);

    private E120_2025MockDevice? generated;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new E120_2025MockDevice(DEVICE_UID);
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
            Assert.That(new NackDescriptionModule().DisplayName, Is.EqualTo("NACK Descriptions"));
            Assert.That(new EnumLabelModule(new Dictionary<ushort, IReadOnlyDictionary<uint, string>>()).DisplayName, Is.EqualTo("Enum Labels"));
            Assert.That(new SupportedParametersEnhancedModule().DisplayName, Is.EqualTo("Supported Parameters Enhanced"));
        }
    }

    [Test]
    public void TestDescribe()
    {
        var module = new NackDescriptionModule(new RDMNackDescription(LAMP_TOO_HOT, "Lamp too hot"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(NackDescriptionModule.IsManufacturerSpecific((ERDM_NackReason)LAMP_TOO_HOT), Is.True);
            Assert.That(NackDescriptionModule.IsManufacturerSpecific(ERDM_NackReason.WRITE_PROTECT), Is.False);
            Assert.That(module.Describe((ERDM_NackReason)LAMP_TOO_HOT), Is.EqualTo("Lamp too hot"));
            Assert.That(module.Describe((ERDM_NackReason)0x8002), Is.Null, "a manufacturer reason without a text");
            Assert.That(module.Describe(ERDM_NackReason.WRITE_PROTECT), Is.EqualTo(nameof(ERDM_NackReason.WRITE_PROTECT)), "the name of the standard");
        }
    }

    [Test]
    public void TestGetNackDescription()
    {
        var answer = request(ERDM_Parameter.NACK_DESCRIPTION, new byte[] { 0x80, 0x01 });
        Assert.That(answer.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(answer.Value, Is.TypeOf<RDMNackDescription>());
        Assert.That(((RDMNackDescription)answer.Value).Description, Is.EqualTo("Lamp too hot"));

        answer = request(ERDM_Parameter.NACK_DESCRIPTION, new byte[] { 0x80, 0x02 });
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "a manufacturer reason without a text");

        // E1.20-2025 10.4.6: only manufacturer reasons (0x8000 - 0xFFFF) are described
        answer = request(ERDM_Parameter.NACK_DESCRIPTION, new byte[] { 0x00, 0x00 });
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "a reason of the standard");
    }

    [Test]
    public void TestGetEnumLabel()
    {
        var answer = request(ERDM_Parameter.ENUM_LABEL, new GetEnumLabelRequest((ushort)ENUM_PID, 1).ToPayloadData());
        Assert.That(answer.Value, Is.TypeOf<RDMEnumLabel>());
        var label = (RDMEnumLabel)answer.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(label.Pid, Is.EqualTo((ushort)ENUM_PID));
            Assert.That(label.EnumIndex, Is.EqualTo(1));
            Assert.That(label.EnumIndexMaximum, Is.EqualTo(2));
            Assert.That(label.Description, Is.EqualTo("Slow"));
        }

        answer = request(ERDM_Parameter.ENUM_LABEL, new GetEnumLabelRequest((ushort)ENUM_PID, 5).ToPayloadData());
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        answer = request(ERDM_Parameter.ENUM_LABEL, new GetEnumLabelRequest((ushort)NACKED_PID, 0).ToPayloadData());
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "not an ENUMERATION");
    }

    [Test]
    public void TestGetSupportedParametersEnhanced()
    {
        var answer = request(ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED, Array.Empty<byte>());
        Assert.That(answer.Value, Is.TypeOf<RDMSupportedParameterEnhanced[]>());
        var entries = ((RDMSupportedParameterEnhanced[])answer.Value).ToDictionary(e => e.Parameter);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(entries.Keys, Is.EquivalentTo(generated!.Parameters));
            Assert.That(entries[ERDM_Parameter.DEVICE_LABEL].GetSupported, Is.True);
            Assert.That(entries[ERDM_Parameter.DEVICE_LABEL].SetSupported, Is.True);
            Assert.That(entries[ERDM_Parameter.DEVICE_INFO].SetSupported, Is.False);
            Assert.That(entries[ENUM_PID].GetSupported, Is.True, "a manufacturer specific parameter without a define");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVICE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);
        while (!mockDevice.AllDataPulled)
            await Task.Delay(100);

        // the labels of the ENUMERATION: read with the descriptions, the define has them
        var model = mockDevice.DeviceModel;
        await Wait.UntilAsync(() => model.EnumLabels.ContainsKey((ushort)ENUM_PID));
        Assert.That(model.EnumLabels[(ushort)ENUM_PID], Is.EqualTo(new Dictionary<uint, string> { [0] = "Off", [1] = "Slow", [2] = "Fast" }));
        var define = MetadataFactory.GetDefine(new ParameterBag(ENUM_PID, PROTOTYPE_MANUFACTURER, generated!.DeviceModelID, generated.SoftwareVersionID));
        Assert.That(define.GetResponse!.Value.TryGetLabeledIntegerTypes(out var labels), Is.True);
        Assert.That(labels.Select(l => (l.Value, l.Name)), Is.EqualTo(new[] { (0L, "Off"), (1L, "Slow"), (2L, "Fast") }));
        Assert.That(mockDevice.Modules.OfType<EnumLabelModule>().Single().Labels, Does.ContainKey((ushort)ENUM_PID));
        await Wait.UntilAsync(() => mockDevice.GetAllParameterValues().ContainsKey(ENUM_PID));
        Assert.That(mockDevice.GetAllParameterValues()[ENUM_PID], Is.EqualTo((byte)1));

        // the NACK with a manufacturer reason: its text is asked for
        var nacks = mockDevice.Modules.OfType<NackDescriptionModule>().Single();
        await Wait.UntilAsync(() => nacks.Descriptions.ContainsKey(LAMP_TOO_HOT));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(nacks.Describe((ERDM_NackReason)LAMP_TOO_HOT), Is.EqualTo("Lamp too hot"));
            Assert.That(await nacks.GetDescription(0x8002), Is.Null);
        }

        // the commands: SET of the ENUMERATION is not supported (only GET is described)
        var enhanced = mockDevice.Modules.OfType<SupportedParametersEnhancedModule>().Single();
        await Wait.UntilAsync(() => enhanced.Entries.Count > 0);
        var spm = model.GetSupportedParameters().Single(p => p.Parameter == ERDM_Parameter.DEVICE_INFO);
        Assert.That(spm.UnsupportedCommandClasses, Is.EqualTo(ERDM_CommandClass.SET));
    }

    private RDMMessage request(ERDM_Parameter parameter, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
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

    private sealed class E120_2025MockDevice : MockGeneratedDevice1
    {
        public override ushort DeviceModelID => 0x4D50;

        public E120_2025MockDevice(UID uid) : base(uid, new IModule[]
        {
            new DescribedModule(),
            new NackDescriptionModule(new RDMNackDescription(LAMP_TOO_HOT, "Lamp too hot")),
            new EnumLabelModule(new Dictionary<ushort, IReadOnlyDictionary<uint, string>>
            {
                [(ushort)ENUM_PID] = new Dictionary<uint, string> { [0] = "Off", [1] = "Slow", [2] = "Fast" },
            }),
            new SupportedParametersEnhancedModule(),
        })
        {
        }
    }

    /// <summary>
    /// Two manufacturer specific parameters described with PARAMETER_DESCRIPTION: an ENUMERATION (GET answers 1) and one whose GET
    /// is answered with a manufacturer specific NACK reason.
    /// </summary>
    private sealed class DescribedModule : AbstractParameterIDModule
    {
        public override string DisplayName => "Described";

        public DescribedModule() : base("Described", ERDM_Parameter.PARAMETER_DESCRIPTION, ENUM_PID, NACKED_PID)
        {
        }

        protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
        {
            var descriptions = new ConcurrentDictionary<object, object>();
            descriptions.TryAdd(ENUM_PID, new RDMParameterDescription(
                parameterId: (ushort)ENUM_PID, pdlSize: 1, dataType: ERDM_DataType.ENUMERATION, commandClass: ERDM_CommandClass.GET,
                minValidValue: 0, maxValidValue: 2, description: "Fictional Speed"));
            descriptions.TryAdd(NACKED_PID, new RDMParameterDescription(
                parameterId: (ushort)NACKED_PID, pdlSize: 1, dataType: ERDM_DataType.UINT8, commandClass: ERDM_CommandClass.GET,
                minValidValue: 0, maxValidValue: 255, description: "Fictional Lamp Level"));
            device.setParameterValue(ERDM_Parameter.PARAMETER_DESCRIPTION, descriptions);
        }

        public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
            => (parameter == ENUM_PID || parameter == NACKED_PID) && command == ERDM_Command.GET_COMMAND;

        protected override RDMMessage handleRequest(RDMMessage message)
        {
            var answer = message.Parameter == NACKED_PID ? new RDMMessage((ERDM_NackReason)LAMP_TOO_HOT) : new RDMMessage() { ParameterData = new byte[] { 1 } };
            answer.DestUID = message.SourceUID;
            answer.SourceUID = message.DestUID;
            answer.Parameter = message.Parameter;
            answer.Command = ERDM_Command.GET_COMMAND_RESPONSE;
            return answer;
        }
    }
}
