using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// STATUS_MESSAGES, CLEAR_STATUS_ID and STATUS_ID_DESCRIPTION (E1.20 10.3): the queue of the generated device and the collected
/// messages of the module of a remote device.
/// </summary>
public class TestStatusMessagesModuleSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B88, 0x0001);
    private const ushort VENDOR_STATUS_ID = 0x8001;
    private const string VENDOR_STATUS_TEXT = "Fan blocked";

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test]
    public async Task TestModuleWithoutADevice()
    {
        var module = new StatusMessagesModule();
        module.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.WARNING, ERDM_StatusMessage.OVERTEMP, 1, 2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.DisplayName, Is.EqualTo("Status Messages"));
            Assert.That(module.StatusMessages, Has.Count.EqualTo(1), "kept without a device");
            Assert.That(module.Entries, Is.Empty, "entries are the messages of a remote device");
            Assert.That(await module.RequestMessages(), Is.False);
            Assert.That(await module.ClearStatusIds(), Is.False);
        }
        module.RemoveStatusMessage(module.StatusMessages.Values.Single());
        Assert.That(module.StatusMessages, Is.Empty);
    }

    [Test]
    public void TestStatusMessageEntry()
    {
        var firstSeen = new DateTime(2026, 1, 2, 3, 4, 5);
        var lastSeen = firstSeen.AddMinutes(1);
        var cleared = new StatusMessageEntry(new RDMStatusMessage(3, ERDM_Status.WARNING_CLEARED, ERDM_StatusMessage.OVERTEMP, -5, 7), "hot", firstSeen, lastSeen);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(cleared.SubDeviceId, Is.EqualTo(3));
            Assert.That(cleared.StatusMessageId, Is.EqualTo((ushort)ERDM_StatusMessage.OVERTEMP));
            Assert.That(cleared.Type, Is.EqualTo(ERDM_Status.WARNING), "the type without the cleared flag");
            Assert.That(cleared.Cleared, Is.True);
            Assert.That(cleared.DataValue1, Is.EqualTo(-5));
            Assert.That(cleared.DataValue2, Is.EqualTo(7));
            Assert.That(cleared.Text, Is.EqualTo("hot"));
            Assert.That(cleared.FirstSeen, Is.EqualTo(firstSeen));
            Assert.That(cleared.LastSeen, Is.EqualTo(lastSeen));
            Assert.That(cleared.ToString(), Is.EqualTo("03:05:05 3 WARNING (cleared): hot"));
        }

        var open = new StatusMessageEntry(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERTEMP), "hot", firstSeen, firstSeen);
        Assert.That(open.Cleared, Is.False);
        Assert.That(open.ToString(), Is.EqualTo("03:04:05 0 ERROR: hot"));
    }

    [Test]
    public void TestStatusTypesAreAnsweredAsInTable10_1()
    {
        var uid = new UID(0x7B88, 0x0010);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var module = generated.Modules.OfType<StatusMessagesModule>().Single();
        module.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ADVISORY, ERDM_StatusMessage.WATTS, 1));
        module.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.WARNING, ERDM_StatusMessage.OVERTEMP, 2));
        module.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERCURRENT, 3));

        // every request type is its own controller, the queue of one controller is emptied by what it was sent
        Assert.That(reported(generated, ERDM_Status.ERROR, new UID(0x7B88, 0x0101)), Is.EqualTo(new short[] { 3 }));
        Assert.That(reported(generated, ERDM_Status.WARNING, new UID(0x7B88, 0x0102)), Is.EqualTo(new short[] { 2, 3 }));
        Assert.That(reported(generated, ERDM_Status.ADVISORY, new UID(0x7B88, 0x0103)), Is.EqualTo(new short[] { 1, 2, 3 }));
    }

    [Test]
    public void TestGetLastMessageRepeatsTheLastAnswer()
    {
        var uid = new UID(0x7B88, 0x0011);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var module = generated.Modules.OfType<StatusMessagesModule>().Single();
        module.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERCURRENT, 3));

        var getLast = request(uid, ERDM_Parameter.STATUS_MESSAGES, PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_MESSAGES, ERDM_Status.GET_LAST_MESSAGE));
        Assert.That(reported(generated, ERDM_Status.ADVISORY, CONTROLLER_UID), Is.EqualTo(new short[] { 3 }));
        var response = generated.ProcessRequestMessage_Internal(getLast);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(((RDMStatusMessage[])response.Value).Select(m => m.DataValue1), Is.EqualTo(new short[] { 3 }), "the last answer again");
    }

    [Test]
    public void TestClearStatusId()
    {
        var uid = new UID(0x7B88, 0x0012);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var module = generated.Modules.OfType<StatusMessagesModule>().Single();
        module.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ERROR, ERDM_StatusMessage.OVERCURRENT, 3));
        int changes = 0;
        module.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(StatusMessagesModule.StatusMessages)) changes++; };

        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.CLEAR_STATUS_ID, Array.Empty<byte>(), ERDM_Command.SET_COMMAND));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ParameterData, Is.Empty);
            Assert.That(module.StatusMessages, Is.Empty, "the queue is flushed");
            Assert.That(changes, Is.EqualTo(1));
        }
        Assert.That(reported(generated, ERDM_Status.ADVISORY, CONTROLLER_UID), Is.Empty);

        // raw bytes: CLEAR_STATUS_ID has no Parameter Data, a payload can not be built from the define
        response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.CLEAR_STATUS_ID, new byte[] { 0x01 }, ERDM_Command.SET_COMMAND));
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR), "CLEAR_STATUS_ID has a PDL of 0");
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteDescribesManufacturerSpecificStatusIds()
    {
        var uid = new UID(0x7B89, 0x0013);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule(), new StatusIdDescriptionModule());
        var generatedModule = generated.Modules.OfType<StatusMessagesModule>().Single();
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.STATUS_ID_DESCRIPTION,
            PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_ID_DESCRIPTION, VENDOR_STATUS_ID)));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(VENDOR_STATUS_TEXT));

        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<StatusMessagesModule>().Single();
        Assert.That(remote.DeviceModel!.GetSupportedParameters().Any(p => p.Parameter == ERDM_Parameter.STATUS_ID_DESCRIPTION && p.IsSupported), Is.True);
        Assert.That(await remote.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.STATUS_ID_DESCRIPTION, VENDOR_STATUS_ID), Is.EqualTo(VENDOR_STATUS_TEXT));

        generatedModule.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.WARNING, (ERDM_StatusMessage)VENDOR_STATUS_ID, 4, 5));
        Assert.That(await module.RequestMessages(), Is.True);
        await Wait.UntilAsync(() => module.Entries.Any(e => e.Text == VENDOR_STATUS_TEXT));
        var entry = module.Entries.Single(e => e.StatusMessageId == VENDOR_STATUS_ID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(entry.Text, Is.EqualTo(VENDOR_STATUS_TEXT), "the text of STATUS_ID_DESCRIPTION");
            Assert.That(entry.Type, Is.EqualTo(ERDM_Status.WARNING));
            Assert.That(entry.DataValue1, Is.EqualTo(4));
            Assert.That(entry.DataValue2, Is.EqualTo(5));
        }

        // a later message with the same ID gets the known text at once
        generatedModule.AddStatusMessage(new RDMStatusMessage(2, ERDM_Status.ERROR, (ERDM_StatusMessage)VENDOR_STATUS_ID, 6));
        Assert.That(await module.RequestMessages(), Is.True);
        await Wait.UntilAsync(() => module.Entries.Count == 2);
        Assert.That(module.Entries.Single(e => e.SubDeviceId == 2).Text, Is.EqualTo(VENDOR_STATUS_TEXT));

        module.ClearEntries();
        Assert.That(module.Entries, Is.Empty);
        Assert.That(generatedModule.StatusMessages, Has.Count.EqualTo(2), "the device keeps its messages");
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteWithoutStatusIdDescriptionShowsTheId()
    {
        var uid = new UID(0x7B8A, 0x0014);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var generatedModule = generated.Modules.OfType<StatusMessagesModule>().Single();
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<StatusMessagesModule>().Single();

        generatedModule.AddStatusMessage(new RDMStatusMessage(0, ERDM_Status.ADVISORY, (ERDM_StatusMessage)VENDOR_STATUS_ID, 4, 5));
        Assert.That(await module.RequestMessages(), Is.True);
        await Wait.UntilAsync(() => module.Entries.Count == 1);
        Assert.That(module.Entries.Single().Text, Does.Contain("8001"), "without a description the ID is shown");
    }

    [Test, MaxTime(120000)]
    public async Task TestRemoteKeepsTheNewestEntries()
    {
        var uid = new UID(0x7B8B, 0x0015);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var generatedModule = generated.Modules.OfType<StatusMessagesModule>().Single();
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<StatusMessagesModule>().Single();

        for (ushort subDevice = 1; subDevice <= StatusMessagesModule.MAX_ENTRIES + 10; subDevice++)
            generatedModule.AddStatusMessage(new RDMStatusMessage(subDevice, ERDM_Status.ADVISORY, ERDM_StatusMessage.WATTS, 1));
        for (int i = 0; i < 20 && module.Entries.Count(e => e.SubDeviceId > 10) < StatusMessagesModule.MAX_ENTRIES; i++)
            await module.RequestMessages();
        // the device tells each message once: a page the polling in the background got comes in a moment later
        await Wait.UntilAsync(() => module.Entries.Count == StatusMessagesModule.MAX_ENTRIES && module.Entries.Any(e => e.SubDeviceId == StatusMessagesModule.MAX_ENTRIES + 10));
        Assert.That(module.Entries, Has.Count.EqualTo(StatusMessagesModule.MAX_ENTRIES), "the oldest go first");
    }

    private static short[] reported(ModuleSpecTestDevice device, ERDM_Status type, UID controller)
    {
        var message = request(device.UID, ERDM_Parameter.STATUS_MESSAGES, PayloadTestTools.GetRequestData(ERDM_Parameter.STATUS_MESSAGES, type));
        message.SourceUID = controller;
        var response = device.ProcessRequestMessage_Internal(message);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        if (response.ParameterData.Length == 0)
            return Array.Empty<short>();
        return ((RDMStatusMessage[])response.Value).Select(m => m.DataValue1).OrderBy(v => v).ToArray();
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

    /// <summary>Answers STATUS_ID_DESCRIPTION for one manufacturer specific status ID.</summary>
    private sealed class StatusIdDescriptionModule : AbstractParameterIDModule
    {
        public StatusIdDescriptionModule() : base("SpecStatusIdDescription", ERDM_Parameter.STATUS_ID_DESCRIPTION)
        {
        }

        public override string DisplayName => "Status ID Description";

        public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
            => parameter == ERDM_Parameter.STATUS_ID_DESCRIPTION && command == ERDM_Command.GET_COMMAND;

        protected override RDMMessage handleRequest(RDMMessage message)
        {
            bool known = message.Value is ushort id && id == VENDOR_STATUS_ID;
            var response = known ? new RDMMessage() : new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE);
            response.SourceUID = message.DestUID;
            response.DestUID = message.SourceUID;
            response.Command = ERDM_Command.GET_COMMAND_RESPONSE;
            response.Parameter = message.Parameter;
            if (known)
                response.ParameterData = PayloadTestTools.GetResponseData(ERDM_Parameter.STATUS_ID_DESCRIPTION, VENDOR_STATUS_TEXT);
            return response;
        }
    }
}
