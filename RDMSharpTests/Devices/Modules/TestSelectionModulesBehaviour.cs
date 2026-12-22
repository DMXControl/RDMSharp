using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;
using static RDMSharp.Metadata.JSON.Command;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>What the tests of CURVE, OUTPUT_RESPONSE_TIME and MODULATION_FREQUENCY need to know about the module.</summary>
public abstract class SelectionModuleAdapter<TModule> where TModule : AbstractParameterIDModule
{
    public abstract ERDM_Parameter Parameter { get; }
    public abstract ERDM_Parameter DescriptionParameter { get; }
    public abstract string ExpectedDisplayName { get; }
    public abstract TModule CreateGenerated(byte initial, params (byte Id, string Text)[] entries);
    public abstract TModule CreateRemote(AbstractRemoteRDMDevice device);
    public abstract byte? CurrentIdOf(TModule module);
    public abstract void SetCurrentId(TModule module, byte? id);
    public abstract byte? CountOf(TModule module);
    public abstract IReadOnlyDictionary<byte, string> DescriptionsOf(TModule module);
    public abstract Task<bool> Select(TModule module, byte id);
    public abstract object Response(byte current, byte count);
    public abstract object Description(byte id, string text);
}

/// <summary>Devices, requests and assertions for the tests of CURVE, OUTPUT_RESPONSE_TIME and MODULATION_FREQUENCY.</summary>
public abstract class SelectionModuleFixtureBase<TModule, TAdapter>
    where TModule : AbstractParameterIDModule
    where TAdapter : SelectionModuleAdapter<TModule>, new()
{
    protected static readonly UID CONTROLLER_UID = new UID(0x7BFF, 0x0001);
    protected static readonly (byte Id, string Text)[] ENTRIES = { (1, "First"), (2, "Second"), (3, "Third") };
    private static readonly TAdapter adapter = new TAdapter();

    /// <summary>Every test uses a manufacturer of its own (the device model is kept per manufacturer, model and software): base + 0..3.</summary>
    protected abstract ushort ManufacturerBase { get; }

    protected static ERDM_Parameter Parameter => adapter.Parameter;
    protected static ERDM_Parameter DescriptionParameter => adapter.DescriptionParameter;
    protected static string ExpectedDisplayName => adapter.ExpectedDisplayName;
    protected static TModule CreateGenerated(byte initial, params (byte Id, string Text)[] entries) => adapter.CreateGenerated(initial, entries);
    protected static TModule CreateRemote(AbstractRemoteRDMDevice device) => adapter.CreateRemote(device);
    protected static byte? CurrentIdOf(TModule module) => adapter.CurrentIdOf(module);
    protected static void SetCurrentId(TModule module, byte? id) => adapter.SetCurrentId(module, id);
    protected static byte? CountOf(TModule module) => adapter.CountOf(module);
    protected static IReadOnlyDictionary<byte, string> DescriptionsOf(TModule module) => adapter.DescriptionsOf(module);
    protected static Task<bool> Select(TModule module, byte id) => adapter.Select(module, id);
    protected static object Response(byte current, byte count) => adapter.Response(current, count);
    protected static object Description(byte id, string text) => adapter.Description(id, text);

    protected UID Uid(int offset) => new UID((ushort)(ManufacturerBase + offset), 0x00534D00u + (uint)offset);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [TearDown]
    public void TearDown() => GlobalTestSetup.DropRequest = null;

    protected static RDMMessage get(UID uid, ERDM_Parameter parameter, byte[]? data = null) => new RDMMessage()
    {
        Command = ERDM_Command.GET_COMMAND,
        DestUID = uid,
        SourceUID = CONTROLLER_UID,
        Parameter = parameter,
        SubDevice = SubDevice.Root,
        ParameterData = data ?? Array.Empty<byte>(),
    };
    protected static RDMMessage set(UID uid, byte[] data) => new RDMMessage()
    {
        Command = ERDM_Command.SET_COMMAND,
        DestUID = uid,
        SourceUID = CONTROLLER_UID,
        Parameter = Parameter,
        SubDevice = SubDevice.Root,
        ParameterData = data,
    };
    private protected static void assertAck(MockGeneratedDevice1 device, RDMMessage request, object expected)
    {
        var response = device.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Parameter, Is.EqualTo(request.Parameter));
            Assert.That(response.Value, Is.EqualTo(expected));
        }
    }
    protected static void assertNack(RDMMessage? response, ERDM_NackReason reason)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(reason));
        }
    }
}

/// <summary>
/// CURVE (E1.37-1 4.6), OUTPUT_RESPONSE_TIME (4.8) and MODULATION_FREQUENCY (4.10) work the same way:
/// GET returns the current setting and the number of settings, the settings are numbered from 1, SET selects one (PDL 1),
/// a setting the device does not have is NACKed with NR_DATA_OUT_OF_RANGE, the description of a setting is read by its number.
/// </summary>
public abstract class SelectionModuleBehaviourTests<TModule, TAdapter> : SelectionModuleFixtureBase<TModule, TAdapter>
    where TModule : AbstractParameterIDModule
    where TAdapter : SelectionModuleAdapter<TModule>, new()
{
    [Test]
    public void TestTheInitialSettingHasToExist()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateGenerated(4, ENTRIES));
    }

    [Test]
    public void TestDuplicateSettingIdThrowsAtTheCaller()
    {
        var ex = Assert.Catch(() => new MockGeneratedDevice1(Uid(0), new IModule[] { CreateGenerated(1, (1, "One"), (1, "One again")) }));
        Assert.That(ex!.ToString(), Does.Contain("already used"));
    }

    [Test]
    public void TestGeneratedAnswersGetAndDescriptions()
    {
        using var generated = new MockGeneratedDevice1(Uid(0), new IModule[] { CreateGenerated(1, ENTRIES) });
        var module = generated.Modules.OfType<TModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.DisplayName, Is.EqualTo(ExpectedDisplayName));
            Assert.That(module.SupportedParameters, Is.EquivalentTo(new[] { Parameter, DescriptionParameter }));
            Assert.That(CurrentIdOf(module), Is.EqualTo(1));
            Assert.That(CountOf(module), Is.EqualTo(3));
        }

        assertAck(generated, get(generated.UID, Parameter), Response(1, 3));
        foreach (var (id, text) in ENTRIES)
            assertAck(generated, get(generated.UID, DescriptionParameter, PayloadTestTools.GetRequestData(DescriptionParameter, id)), Description(id, text));

        // valid are 1 to the number of settings; the define has no setting 0, the parser refuses to build it, so the byte is needed here
        assertNack(generated.ProcessRequestMessage_Internal(get(generated.UID, DescriptionParameter, new byte[] { 0x00 })), ERDM_NackReason.DATA_OUT_OF_RANGE);
        assertNack(generated.ProcessRequestMessage_Internal(get(generated.UID, DescriptionParameter, PayloadTestTools.GetRequestData(DescriptionParameter, (byte)4))), ERDM_NackReason.DATA_OUT_OF_RANGE);
    }

    [Test]
    public void TestSetSelectsASetting()
    {
        using var generated = new MockGeneratedDevice1(Uid(0), new IModule[] { CreateGenerated(1, ENTRIES) });
        var module = generated.Modules.OfType<TModule>().Single();

        var response = generated.ProcessRequestMessage_Internal(set(generated.UID, PayloadTestTools.SetRequestData(Parameter, (byte)2)));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.PDL, Is.Zero, "the SET response has no data");
            Assert.That(CurrentIdOf(module), Is.EqualTo(2));
        }
        assertAck(generated, get(generated.UID, Parameter), Response(2, 3));
    }

    [TestCase((byte)0)]
    [TestCase((byte)4)]
    [TestCase((byte)255)]
    public void TestSetOfASettingTheDeviceDoesNotHaveIsDataOutOfRange(byte id)
    {
        using var generated = new MockGeneratedDevice1(Uid(0), new IModule[] { CreateGenerated(2, ENTRIES) });
        var module = generated.Modules.OfType<TModule>().Single();

        // the define has no setting 0, the parser refuses to build it, so the byte is needed for it
        byte[] data = id == 0 ? new byte[] { 0x00 } : PayloadTestTools.SetRequestData(Parameter, id);
        assertNack(generated.ProcessRequestMessage_Internal(set(generated.UID, data)), ERDM_NackReason.DATA_OUT_OF_RANGE);
        Assert.That(CurrentIdOf(module), Is.EqualTo(2), "a rejected SET does not change the setting");
        assertAck(generated, get(generated.UID, Parameter), Response(2, 3));
    }

    [Test]
    public void TestSetWithAWrongLengthIsAFormatError()
    {
        using var generated = new MockGeneratedDevice1(Uid(0), new IModule[] { CreateGenerated(1, ENTRIES) });
        var module = generated.Modules.OfType<TModule>().Single();

        // the parser can not build a payload of the wrong length, so the bytes are needed here (the SET has a PDL of 1)
        assertNack(generated.ProcessRequestMessage_Internal(set(generated.UID, Array.Empty<byte>())), ERDM_NackReason.FORMAT_ERROR);
        assertNack(generated.ProcessRequestMessage_Internal(set(generated.UID, new byte[] { 0x02, 0x02 })), ERDM_NackReason.FORMAT_ERROR);
        // the module checks the data itself as well, when it gets a request directly
        assertNack(module.HandleRequest(set(generated.UID, Array.Empty<byte>())), ERDM_NackReason.FORMAT_ERROR);
        Assert.That(CurrentIdOf(module), Is.EqualTo(1));
    }

    [Test]
    public async Task TestGeneratedSelectsOnlyItsOwnSettings()
    {
        using var generated = new MockGeneratedDevice1(Uid(0), new IModule[] { CreateGenerated(1, ENTRIES) });
        var module = generated.Modules.OfType<TModule>().Single();

        await Assert.ThatAsync(() => Select(module, 9), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(await Select(module, 3), Is.True);
        Assert.That(CurrentIdOf(module), Is.EqualTo(3));
        assertAck(generated, get(generated.UID, Parameter), Response(3, 3));

        SetCurrentId(module, null);
        Assert.That(CurrentIdOf(module), Is.EqualTo(3), "null is no setting");
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteReadsTheSettingsAndSelectsOne()
    {
        var uid = Uid(1);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { CreateGenerated(1, ENTRIES) });
        var generatedModule = generated.Modules.OfType<TModule>().Single();
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.Modules.OfType<TModule>().Any());
        var module = remote.Modules.OfType<TModule>().Single();
        await Wait.UntilAsync(() => CurrentIdOf(module) == 1 && DescriptionsOf(module).Count == 3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(CurrentIdOf(module), Is.EqualTo(1));
            Assert.That(CountOf(module), Is.EqualTo(3));
            Assert.That(DescriptionsOf(module), Is.EquivalentTo(ENTRIES.ToDictionary(e => e.Id, e => e.Text)));
        }

        await Assert.ThatAsync(() => Select(module, 9), Throws.TypeOf<ArgumentOutOfRangeException>(), "the device has no such setting");
        Assert.That(await Select(module, 2), Is.True);
        await Wait.UntilAsync(() => CurrentIdOf(generatedModule) == 2 && CurrentIdOf(module) == 2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CurrentIdOf(generatedModule), Is.EqualTo(2));
            Assert.That(CurrentIdOf(module), Is.EqualTo(2));
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteWithoutDescriptionsStillKnowsTheSettings()
    {
        var uid = Uid(2);
        using var generated = new MockGeneratedDevice1(uid);
        using var remote = new ValueInjectDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);

        // the device reported the setting, but no description of it (yet)
        remote.Inject(Parameter, Response(1, 3));
        using var module = CreateRemote(remote);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CurrentIdOf(module), Is.EqualTo(1));
            Assert.That(CountOf(module), Is.EqualTo(3));
            Assert.That(DescriptionsOf(module).Keys, Is.EquivalentTo(new byte[] { 1, 2, 3 }), "every setting can be selected, also without a description");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteKeepsTheSettingWhenTheDeviceRejectsTheSet()
    {
        var uid = Uid(3);
        var sets = new ConcurrentQueue<RDMMessage>();
        GlobalTestSetup.DropRequest = m =>
        {
            if (m.DestUID == uid && m.Command == ERDM_Command.SET_COMMAND && m.Parameter == Parameter)
                sets.Enqueue(m);
            return false;
        };
        // the device does not know the parameter at all: it answers the SET with a NACK
        using var generated = new MockGeneratedDevice1(uid);
        using var remote = new ValueInjectDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = CreateRemote(remote);
        remote.Inject(Parameter, Response(1, 3));
        await Wait.UntilAsync(() => CurrentIdOf(module) == 1);
        Assert.That(CurrentIdOf(module), Is.EqualTo(1));

        SetCurrentId(module, 2);
        await Wait.UntilAsync(() => !sets.IsEmpty);
        await Wait.UntilAsync(() => CurrentIdOf(module) == 1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sets.Select(s => s.Value), Has.Some.EqualTo((byte)2), "the new setting is sent to the device");
            Assert.That(CurrentIdOf(module), Is.EqualTo(1), "the device rejected it: the module shows what the device has");
        }
    }
}

[TestFixture]
public class TestCurveModuleBehaviour : SelectionModuleBehaviourTests<CurveModule, CurveAdapter>
{
    protected override ushort ManufacturerBase => 0x7BC0;
}

[TestFixture]
public class TestOutputResponseTimeModuleBehaviour : SelectionModuleBehaviourTests<OutputResponseTimeModule, OutputResponseTimeAdapter>
{
    protected override ushort ManufacturerBase => 0x7BC4;
}

[TestFixture]
public class TestModulationFrequencyModuleBehaviour : SelectionModuleBehaviourTests<ModulationFrequencyModule, ModulationFrequencyAdapter>
{
    protected override ushort ManufacturerBase => 0x7BC8;
}

public sealed class CurveAdapter : SelectionModuleAdapter<CurveModule>
{
    public override ERDM_Parameter Parameter => ERDM_Parameter.CURVE;
    public override ERDM_Parameter DescriptionParameter => ERDM_Parameter.CURVE_DESCRIPTION;
    public override string ExpectedDisplayName => "Curve";
    public override CurveModule CreateGenerated(byte initial, params (byte Id, string Text)[] entries)
        => new CurveModule(initial, entries.Select(e => new RDMCurveDescription(e.Id, e.Text)).ToArray());
    public override CurveModule CreateRemote(AbstractRemoteRDMDevice device) => new CurveModule(device);
    public override byte? CurrentIdOf(CurveModule module) => module.CurrentId;
    public override void SetCurrentId(CurveModule module, byte? id) => module.CurrentId = id;
    public override byte? CountOf(CurveModule module) => module.Count;
    public override IReadOnlyDictionary<byte, string> DescriptionsOf(CurveModule module) => module.IdDescriptionPair;
    public override Task<bool> Select(CurveModule module, byte id) => module.SetCurve(id);
    public override object Response(byte current, byte count) => new RDMCurve(current, count);
    public override object Description(byte id, string text) => new RDMCurveDescription(id, text);
}

public sealed class OutputResponseTimeAdapter : SelectionModuleAdapter<OutputResponseTimeModule>
{
    public override ERDM_Parameter Parameter => ERDM_Parameter.OUTPUT_RESPONSE_TIME;
    public override ERDM_Parameter DescriptionParameter => ERDM_Parameter.OUTPUT_RESPONSE_TIME_DESCRIPTION;
    public override string ExpectedDisplayName => "Output Response Time";
    public override OutputResponseTimeModule CreateGenerated(byte initial, params (byte Id, string Text)[] entries)
        => new OutputResponseTimeModule(initial, entries.Select(e => new RDMOutputResponseTimeDescription(e.Id, e.Text)).ToArray());
    public override OutputResponseTimeModule CreateRemote(AbstractRemoteRDMDevice device) => new OutputResponseTimeModule(device);
    public override byte? CurrentIdOf(OutputResponseTimeModule module) => module.CurrentId;
    public override void SetCurrentId(OutputResponseTimeModule module, byte? id) => module.CurrentId = id;
    public override byte? CountOf(OutputResponseTimeModule module) => module.Count;
    public override IReadOnlyDictionary<byte, string> DescriptionsOf(OutputResponseTimeModule module) => module.IdDescriptionPair;
    public override Task<bool> Select(OutputResponseTimeModule module, byte id) => module.SetOutputResponseTime(id);
    public override object Response(byte current, byte count) => new RDMOutputResponseTime(current, count);
    public override object Description(byte id, string text) => new RDMOutputResponseTimeDescription(id, text);
}

public sealed class ModulationFrequencyAdapter : SelectionModuleAdapter<ModulationFrequencyModule>
{
    public override ERDM_Parameter Parameter => ERDM_Parameter.MODULATION_FREQUENCY;
    public override ERDM_Parameter DescriptionParameter => ERDM_Parameter.MODULATION_FREQUENCY_DESCRIPTION;
    public override string ExpectedDisplayName => "Modulation Frequency";
    public override ModulationFrequencyModule CreateGenerated(byte initial, params (byte Id, string Text)[] entries)
        => new ModulationFrequencyModule(initial, entries.Select(e => new RDMModulationFrequencyDescription(e.Id, frequencyOf(e.Id), e.Text)).ToArray());
    public override ModulationFrequencyModule CreateRemote(AbstractRemoteRDMDevice device) => new ModulationFrequencyModule(device);
    public override byte? CurrentIdOf(ModulationFrequencyModule module) => module.CurrentId;
    public override void SetCurrentId(ModulationFrequencyModule module, byte? id) => module.CurrentId = id;
    public override byte? CountOf(ModulationFrequencyModule module) => module.Count;
    public override IReadOnlyDictionary<byte, string> DescriptionsOf(ModulationFrequencyModule module) => module.IdDescriptionPair;
    public override Task<bool> Select(ModulationFrequencyModule module, byte id) => module.SetModulationFrequency(id);
    public override object Response(byte current, byte count) => new RDMModulationFrequency(current, count);
    public override object Description(byte id, string text) => new RDMModulationFrequencyDescription(id, frequencyOf(id), text);
    private static uint frequencyOf(byte id) => 1000u * id;
}

/// <summary>
/// A remote device that gets a parameter value like a real response (the payload is parsed with the define, then stored in the cache),
/// e.g. a value the device reports after it was changed at the device itself.
/// </summary>
internal sealed class ValueInjectDevice : AbstractMockDevice
{
    public ValueInjectDevice(UID uid) : base(uid)
    {
    }

    protected sealed override AbstractMockSubDevice createSubDevice(UID uid, SubDevice subDevice) => new MockSubDevice(uid, subDevice);

    protected override void OnDispose()
    {
    }

    /// <summary>Stores <paramref name="value"/> as GET response of <paramref name="parameter"/>, under <paramref name="index"/> for an indexed parameter.</summary>
    public void Inject(ERDM_Parameter parameter, object value, object? index = null)
    {
        var define = MetadataFactory.GetDefine(new ParameterBag(parameter));
        var branch = MetadataFactory.ParseDataToPayload(define, ECommandDublicate.GetResponse, PayloadTestTools.GetResponseData(parameter, value));
        updateParameterValuesDataTreeBranch(index is null ? new ParameterDataCacheBag(parameter) : new ParameterDataCacheBag(parameter, index), branch);
    }
}
