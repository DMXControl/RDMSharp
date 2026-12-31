using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharp.RDM.Device.Module.Generic;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;
using System.Text.Json;
using static RDMSharp.Metadata.JSON.Command;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The generic modules a controller builds from the define of a manufacturer specific parameter: they show the value the device reports,
/// and change it with a SET of the parameter. All defines and parameters are invented.
/// </summary>
public class TestGenericModulesBehaviour
{
    private const ERDM_Parameter PID = (ERDM_Parameter)0x9400;
    private const ERDM_Parameter PID_LEVEL = (ERDM_Parameter)0x8101;
    private const ERDM_Parameter PID_ENABLED = (ERDM_Parameter)0x8102;
    private const ERDM_Parameter PID_NAME = (ERDM_Parameter)0x8103;
    private const ERDM_Parameter PID_MODE = (ERDM_Parameter)0x8104;
    private const ERDM_Parameter PID_ACTION = (ERDM_Parameter)0x8105;
    private const ERDM_Parameter PID_PAIR = (ERDM_Parameter)0x8106;
    internal const ERDM_Parameter PID_SCALED = (ERDM_Parameter)0x8107;

    private static UID uid(int offset) => new UID((ushort)(0x7BE0 + offset), 0x00474D00u + (uint)offset);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [TearDown]
    public void TearDown() => GlobalTestSetup.DropRequest = null;

    #region defines
    internal static string Json(ushort manufacturer, ERDM_Parameter pid, string? getResponse, string? setRequest, string name = "VENDOR_PARAMETER", string? displayName = "Vendor Parameter", string getRequest = "[]")
    {
        string display = displayName is null ? "" : $"\"displayName\": \"{displayName}\",";
        string get = getResponse is null ? "" : $"\"get_request_subdevice_range\": [ \"root\" ], \"get_request\": {getRequest}, \"get_response\": {getResponse},";
        string set = setRequest is null ? "" : $"\"set_request_subdevice_range\": [ \"root\" ], \"set_request\": {setRequest}, \"set_response\": [],";
        return $$"""
        {
          "name": "{{name}}",
          {{display}}
          "manufacturer_id": {{manufacturer}},
          "pid": {{(ushort)pid}},
          {{get}}
          {{set}}
          "version": 1
        }
        """;
    }
    private static MetadataJSONObjectDefine define(string? getResponse, string? setRequest, string name = "VENDOR_PARAMETER", string? displayName = "Vendor Parameter")
        => JsonSerializer.Deserialize<MetadataJSONObjectDefine>(Json(0x7BE0, PID, getResponse, setRequest, name, displayName))!;

    private static IGenericModule? create(MetadataJSONObjectDefine define, ERDM_Parameter parameter = PID)
        => GenericModuleFactory.TryCreate(null!, parameter, define, out var module) ? module : null;
    #endregion

    #region the module from the define
    [TestCase("int8", typeof(sbyte))]
    [TestCase("int16", typeof(short))]
    [TestCase("uint32", typeof(uint))]
    [TestCase("int32", typeof(int))]
    [TestCase("uint64", typeof(ulong))]
    [TestCase("int64", typeof(long))]
    public void TestEveryIntegerTypeKeepsItsType(string type, Type expected)
    {
        var module = create(define($$"""[ { "name": "value", "type": "{{type}}" } ]""", "\"get_response\""));
        Assert.That(module, Is.Not.Null);
        Assert.That(module!.GetType(), Is.EqualTo(typeof(GenericNumericModule<>).MakeGenericType(expected)), "the value of the device is stored with the type of the field");
        dynamic numeric = module;
        using (Assert.EnterMultipleScope())
        {
            Assert.That((object)numeric.MinValue, Is.EqualTo(expected.GetField("MinValue")!.GetValue(null)), "without ranges the whole type is valid");
            Assert.That((object)numeric.MaxValue, Is.EqualTo(expected.GetField("MaxValue")!.GetValue(null)));
            Assert.That(module.SupportedCommandClass, Is.EqualTo(ERDM_CommandClass.GET | ERDM_CommandClass.SET));
        }
    }

    [Test]
    public void TestChoiceOfASignedType()
    {
        var module = create(define("""[ { "name": "mode", "type": "int16", "restrictToLabeled": true, "labels": [ { "name": "Minus", "value": -1 }, { "name": "Plus", "displayName": "Plus One", "value": 1 } ] } ]""", null));
        Assert.That(module, Is.TypeOf<GenericLabeledIntegerModule<short>>());
        var labeled = (GenericLabeledIntegerModule<short>)module!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(labeled.Labels.Select(l => (l.Key, l.Value)), Is.EqualTo(new[] { (-1L, "Minus"), (1L, "Plus One") }), "the display name of a label is preferred");
            Assert.That(labeled.SupportedCommandClass, Is.EqualTo(ERDM_CommandClass.GET));
        }
    }

    [Test]
    public void TestSingleFieldAndUnit()
    {
        // a command can be one field instead of a list of fields
        var module = create(define("""{ "name": "temperature", "type": "int16", "units": 1 }""", "\"get_response\""));
        Assert.That(module, Is.TypeOf<GenericNumericModule<short>>());
        var numeric = (GenericNumericModule<short>)module!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(numeric.Unit, Is.EqualTo(ERDM_SensorUnit.CENTIGRADE));
            Assert.That(numeric.Define, Is.Not.Null);
            Assert.That(numeric.DisplayName, Is.EqualTo("Vendor Parameter"));
            Assert.That(numeric.Labels, Is.Empty);
        }
    }

    [Test]
    public void TestDisplayNameFallsBackToTheName()
    {
        var module = create(define("""[ { "name": "label", "type": "string", "minLength": 2 } ]""", null, name: "VENDOR_NAME", displayName: null));
        Assert.That(module, Is.TypeOf<GenericStringModule>());
        var text = (GenericStringModule)module!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(text.DisplayName, Is.EqualTo("VENDOR_NAME"));
            Assert.That(text.MinLength, Is.EqualTo(2u));
            Assert.That(text.MaxLength, Is.EqualTo(32u), "an RDM text has at most 32 characters");
            Assert.That(text.Define, Is.Not.Null);
        }
    }

    [Test]
    public void TestBooleanWithoutLabels()
    {
        var module = create(define("""[ { "name": "enabled", "type": "boolean" } ]""", null));
        Assert.That(module, Is.TypeOf<GenericBooleanModule>());
        var boolean = (GenericBooleanModule)module!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(boolean.FalseLabel, Is.Null);
            Assert.That(boolean.TrueLabel, Is.Null);
            Assert.That(boolean.Define, Is.Not.Null);
        }
    }

    [Test]
    public void TestNothingToGetOrSetIsNoModule()
    {
        Assert.That(create(define(null, null)), Is.Null);
    }

    [Test]
    public void TestEstaParameterWithAnEnumIsNotGeneric()
    {
        // LAMP_STATE is one field, but RDMSharp stores its enum for it, not the raw value
        var lampState = MetadataFactory.GetDefine(new ParameterBag(ERDM_Parameter.LAMP_STATE));
        Assert.That(create(lampState, ERDM_Parameter.LAMP_STATE), Is.Null);
    }

    [Test]
    public void TestWithoutDeviceNothingIsCreated()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GenericModuleFactory.TryCreate(null!, PID, out var module), Is.False);
            Assert.That(module, Is.Null);
            Assert.That(GenericModuleFactory.CreateMissing(null!, Array.Empty<IParameterIDModule>(), out var replaced), Is.Empty);
            Assert.That(replaced, Is.Empty);
        }
    }

    [Test]
    public async Task TestActionFromTheDefine()
    {
        var action = define(null, "[]", displayName: "Recalibrate");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GenericActionModule.IsAction(action), Is.True, "SET without data and without GET");
            Assert.That(GenericActionModule.IsAction(define("""[ { "name": "x", "type": "uint8" } ]""", "[]")), Is.False, "a parameter with GET has a value");
            Assert.That(GenericActionModule.IsAction(define(null, """[ { "name": "x", "type": "uint8" } ]""")), Is.False, "a SET with data sets a value");
            Assert.That(GenericActionModule.IsAction(null!), Is.False);
        }

        var module = new GenericActionModule(null!, action, PID, true);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Parameter, Is.EqualTo(PID));
            Assert.That(module.Define, Is.SameAs(action));
            Assert.That(module.DisplayName, Is.EqualTo("Recalibrate"));
            Assert.That(module.Name, Is.EqualTo("Generic_0x7BE0_0x9400"));
            Assert.That(module.SupportedCommandClass, Is.EqualTo(ERDM_CommandClass.SET));
            Assert.That(module.IsManufacturerInternal, Is.True);
            Assert.That(await module.PerformAsync(), Is.False, "without a device there is nothing to send to");
            Assert.That(module.Value, Is.Null, "a SET without data sends no value");
        }
    }

    [Test]
    public void TestSetWithOnlyOneValueIsAnAction()
    {
        // e.g. an "unlink": SET only, the one number can only be 1 ("Perform Unlink")
        var labeled = define(null, """[ { "name": "unlink", "type": "uint8", "ranges": [ { "minimum": 1, "maximum": 1 } ], "restrictToLabeled": true, "labels": [ { "name": "Perform Unlink", "value": 1 } ] } ]""");
        var range = define(null, """[ { "name": "go", "type": "uint16", "ranges": [ { "minimum": 5, "maximum": 5 } ] } ]""");
        var twoLabels = define(null, """[ { "name": "mode", "type": "uint8", "restrictToLabeled": true, "labels": [ { "name": "A", "value": 1 }, { "name": "B", "value": 2 } ] } ]""");
        var withGet = define("""[ { "name": "unlink", "type": "uint8", "restrictToLabeled": true, "labels": [ { "name": "On", "value": 1 } ] } ]""", "\"get_response\"");
        var unlink = create(labeled) as GenericActionModule;
        var go = create(range) as GenericActionModule;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(unlink, Is.Not.Null, "one labeled value: a button, no choice with one entry");
            Assert.That(unlink!.Value, Is.EqualTo((byte)1), "sent with the type of the field");
            Assert.That(unlink.ValueName, Is.EqualTo("Perform Unlink"));
            Assert.That(go, Is.Not.Null, "ranges that allow one value");
            Assert.That(go!.Value, Is.EqualTo((ushort)5));
            Assert.That(go.ValueName, Is.Null);
            Assert.That(create(twoLabels), Is.Not.InstanceOf<GenericActionModule>(), "two values: a choice");
            Assert.That(create(withGet), Is.Not.InstanceOf<GenericActionModule>(), "with GET it has a current value");
        }
    }

    [Test]
    public void TestValueWithoutDevice()
    {
        var numeric = (GenericNumericModule<byte>)create(define("""[ { "name": "level", "type": "uint8" } ]""", "\"get_response\""))!;
        var text = (GenericStringModule)create(define("""[ { "name": "label", "type": "string" } ]""", "\"get_response\""))!;
        var boolean = (GenericBooleanModule)create(define("""[ { "name": "on", "type": "boolean" } ]""", "\"get_response\""))!;
        var changed = new List<string?>();
        numeric.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        numeric.Value = 5;
        numeric.Value = null;
        text.Value = "Stage";
        boolean.Value = true;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(numeric.Value, Is.EqualTo((byte)5), "null is no value");
            Assert.That(numeric.CurrentValue, Is.EqualTo((byte)5));
            Assert.That(numeric.ValueText, Is.EqualTo("5"));
            Assert.That(text.Value, Is.EqualTo("Stage"));
            Assert.That(text.CurrentValue, Is.EqualTo("Stage"));
            Assert.That(boolean.Value, Is.True);
            Assert.That(boolean.CurrentValue, Is.EqualTo(true));
        }
    }
    #endregion

    #region the modules of a device
    internal sealed class VendorDevice : IDisposable
    {
        public readonly MockGeneratedDevice1 Generated;
        public readonly MockDevice Remote;
        public readonly IReadOnlyDictionary<ERDM_Parameter, VendorParameterModule> Parameters;

        private VendorDevice(MockGeneratedDevice1 generated, MockDevice remote, IReadOnlyDictionary<ERDM_Parameter, VendorParameterModule> parameters)
        {
            Generated = generated;
            Remote = remote;
            Parameters = parameters;
        }

        public static async Task<VendorDevice> CreateAsync(UID deviceUid)
        {
            ushort m = deviceUid.ManufacturerID;
            var jsons = new (ERDM_Parameter Pid, string Json, string? Field, object? Value)[]
            {
                (PID_LEVEL, Json(m, PID_LEVEL, """[ { "name": "level", "type": "uint16", "ranges": [ { "minimum": 0, "maximum": 1000 } ] } ]""", "\"get_response\"", "VENDOR_LEVEL", "Level"), "level", (ushort)500),
                (PID_ENABLED, Json(m, PID_ENABLED, """[ { "name": "enabled", "type": "boolean", "labels": [ { "name": "Off", "value": false }, { "name": "On", "value": true } ] } ]""", "\"get_response\"", "VENDOR_ENABLED", "Enabled"), "enabled", true),
                (PID_NAME, Json(m, PID_NAME, """[ { "name": "name", "type": "string", "maxLength": 16 } ]""", "\"get_response\"", "VENDOR_NAME", "Name"), "name", "Hello"),
                (PID_MODE, Json(m, PID_MODE, """[ { "name": "mode", "type": "uint8", "restrictToLabeled": true, "labels": [ { "name": "Slow", "value": 0 }, { "name": "Fast", "value": 1 } ] } ]""", "\"get_response\"", "VENDOR_MODE", "Mode"), "mode", (byte)1),
                (PID_ACTION, Json(m, PID_ACTION, null, "[]", "VENDOR_ACTION", "Recalibrate"), null, null),
                (PID_PAIR, Json(m, PID_PAIR, """[ { "name": "x", "type": "uint8" }, { "name": "y", "type": "uint8" } ]""", null, "VENDOR_PAIR", "Pair"), null, null),
                (PID_SCALED, Json(m, PID_SCALED, """[ { "name": "scaled", "type": "uint16", "prefixPower": -1 } ]""", null, "VENDOR_SCALED", "Scaled"), "scaled", 12.3),
            };
            var modules = new Dictionary<ERDM_Parameter, VendorParameterModule>();
            foreach (var (pid, json, field, value) in jsons)
                modules[pid] = new VendorParameterModule(pid, JsonSerializer.Deserialize<MetadataJSONObjectDefine>(json)!, field, value);
            var generated = new MockGeneratedDevice1(deviceUid, modules.Values.ToArray());
            // the controller knows the defines of the device (as from METADATA_JSON)
            foreach (var (pid, json, _, _) in jsons)
                Assert.That(MetadataFactory.TryAddDefineFromJson(deviceUid, generated.DeviceInfo, pid, json, out _, out var reason), Is.True, reason);

            var remote = new MockDevice(deviceUid);
            await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
            await Wait.UntilAsync(() => remote.Modules.OfType<IGenericModule>().Count() >= 5);
            return new VendorDevice(generated, remote, modules);
        }

        public T Module<T>(ERDM_Parameter parameter) where T : IParameterIDModule
            => Remote.Modules.OfType<T>().Single(m => m.SupportedParameters.Contains(parameter));

        public void Dispose()
        {
            Remote.Dispose();
            Generated.Dispose();
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteBuildsAModuleForEverySimpleParameter()
    {
        using var device = await VendorDevice.CreateAsync(uid(0));
        var level = device.Module<GenericNumericModule<ushort>>(PID_LEVEL);
        var enabled = device.Module<GenericBooleanModule>(PID_ENABLED);
        var name = device.Module<GenericStringModule>(PID_NAME);
        var mode = device.Module<GenericLabeledIntegerModule<byte>>(PID_MODE);
        var action = device.Module<GenericActionModule>(PID_ACTION);
        await Wait.UntilAsync(() => level.Value == 500 && enabled.Value == true && name.Value == "Hello" && mode.Value == 1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(level.Value, Is.EqualTo((ushort)500));
            Assert.That(level.MinValue, Is.EqualTo((ushort)0));
            Assert.That(level.MaxValue, Is.EqualTo((ushort)1000));
            Assert.That(level.DisplayName, Is.EqualTo("Level"));
            Assert.That(enabled.Value, Is.True);
            Assert.That(enabled.TrueLabel, Is.EqualTo("On"));
            Assert.That(name.Value, Is.EqualTo("Hello"));
            Assert.That(name.MaxLength, Is.EqualTo(16u));
            Assert.That(mode.Value, Is.EqualTo((byte)1));
            Assert.That(action.SupportedCommandClass, Is.EqualTo(ERDM_CommandClass.SET));
            Assert.That(action.IsManufacturerInternal, Is.False);
            Assert.That(device.Remote.Modules.OfType<IGenericModule>().Select(m => m.Parameter), Has.None.EqualTo(PID_PAIR), "two fields need a module written for them");
            Assert.That(device.Remote.Modules.OfType<FallbackParameterModule>().Select(m => m.Parameter), Has.Some.EqualTo(PID_PAIR), "every parameter of the device has a module");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteChangesTheValues()
    {
        using var device = await VendorDevice.CreateAsync(uid(1));
        var level = device.Module<GenericNumericModule<ushort>>(PID_LEVEL);
        var enabled = device.Module<GenericBooleanModule>(PID_ENABLED);
        var name = device.Module<GenericStringModule>(PID_NAME);
        var mode = device.Module<GenericLabeledIntegerModule<byte>>(PID_MODE);
        await Wait.UntilAsync(() => level.Value == 500 && enabled.Value == true && name.Value == "Hello" && mode.Value == 1);

        Assert.That(await level.SetValueAsync(750), Is.True);
        Assert.That(await enabled.SetValueAsync(false), Is.True);
        Assert.That(await name.SetValueAsync("World"), Is.True);
        Assert.That(await mode.SetValueAsync(0), Is.True);
        await Wait.UntilAsync(() => level.Value == 750 && enabled.Value == false && name.Value == "World" && mode.Value == 0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(device.Parameters[PID_LEVEL].Value, Is.EqualTo((ushort)750), "the device got the SET");
            Assert.That(device.Parameters[PID_ENABLED].Value, Is.EqualTo(false));
            Assert.That(device.Parameters[PID_NAME].Value, Is.EqualTo("World"));
            Assert.That(device.Parameters[PID_MODE].Value, Is.EqualTo((byte)0));
            Assert.That(level.Value, Is.EqualTo((ushort)750), "the module shows the new value");
            Assert.That(enabled.Value, Is.False);
            Assert.That(name.Value, Is.EqualTo("World"));
            Assert.That(mode.Value, Is.EqualTo((byte)0));
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestValuePropertySendsOnlyAChange()
    {
        var deviceUid = uid(2);
        var sets = new ConcurrentQueue<RDMMessage>();
        GlobalTestSetup.DropRequest = m =>
        {
            if (m.DestUID == deviceUid && m.Command == ERDM_Command.SET_COMMAND)
                sets.Enqueue(m);
            return false;
        };
        using var device = await VendorDevice.CreateAsync(deviceUid);
        var level = device.Module<GenericNumericModule<ushort>>(PID_LEVEL);
        var enabled = device.Module<GenericBooleanModule>(PID_ENABLED);
        var name = device.Module<GenericStringModule>(PID_NAME);
        await Wait.UntilAsync(() => level.Value == 500 && enabled.Value == true && name.Value == "Hello");

        level.Value = 600;
        enabled.Value = false;
        name.Value = "Changed";
        await Wait.UntilAsync(() => Equals(device.Parameters[PID_LEVEL].Value, (ushort)600) && Equals(device.Parameters[PID_ENABLED].Value, false) && Equals(device.Parameters[PID_NAME].Value, "Changed"));
        await Wait.UntilAsync(() => level.Value == 600);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(device.Parameters[PID_LEVEL].Value, Is.EqualTo((ushort)600));
            Assert.That(device.Parameters[PID_ENABLED].Value, Is.EqualTo(false));
            Assert.That(device.Parameters[PID_NAME].Value, Is.EqualTo("Changed"));
        }

        int before = sets.Count(s => s.Parameter == PID_LEVEL);
        level.Value = 600;
        await Task.Delay(300);
        Assert.That(sets.Count(s => s.Parameter == PID_LEVEL), Is.EqualTo(before), "the value the device already has is not sent again");
    }

    private sealed class ChoiceModule(AbstractRemoteRDMDevice device, ERDM_Parameter parameter) : AbstractChoiceModule(device, "VendorChoice", parameter)
    {
        public override string DisplayName => "Vendor Choice";
    }

    [Test, MaxTime(60000)]
    public async Task TestChoiceWithTheTextsOfTheDefine()
    {
        using var device = await VendorDevice.CreateAsync(uid(9));
        using var choice = new ChoiceModule(device.Remote, PID_MODE);
        using var unknown = new ChoiceModule(device.Remote, (ERDM_Parameter)0x8FFE);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(choice.IdDescriptionPair, Is.EquivalentTo(new Dictionary<byte, string> { [0] = "Slow", [1] = "Fast" }));
            Assert.That(choice.CurrentId, Is.EqualTo((byte)1), "the value the device already had");
            Assert.That(choice.Count, Is.Null, "the device does not tell the number of values");
            Assert.That(unknown.IdDescriptionPair, Is.Empty, "no define, no texts");
            Assert.That(unknown.CurrentId, Is.Null);
        }

        choice.CurrentId = 0;
        await Wait.UntilAsync(() => choice.CurrentId == 0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(choice.CurrentId, Is.EqualTo((byte)0));
            Assert.That(device.Parameters[PID_MODE].Value, Is.EqualTo((byte)0), "the device got the SET");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemotePerformsTheAction()
    {
        using var device = await VendorDevice.CreateAsync(uid(3));
        var action = device.Module<GenericActionModule>(PID_ACTION);
        Assert.That(await action.PerformAsync(), Is.True);
        Assert.That(device.Parameters[PID_ACTION].SetCount, Is.EqualTo(1), "one SET without data");
    }

    [Test, MaxTime(60000)]
    public async Task TestFallbackIsReplacedOnceTheDefineAllowsIt()
    {
        using var device = await VendorDevice.CreateAsync(uid(4));
        var others = device.Remote.Modules.OfType<IParameterIDModule>()
            .Where(m => !m.SupportedParameters.Contains(PID_LEVEL) && !m.SupportedParameters.Contains(PID_ACTION)).ToList();
        using var levelFallback = new FallbackParameterModule(device.Remote, PID_LEVEL, null!, "VENDOR_LEVEL", false);
        using var actionFallback = new FallbackParameterModule(device.Remote, PID_ACTION, null!, "VENDOR_ACTION", false);

        var created = GenericModuleFactory.CreateMissing(device.Remote, others.Append(levelFallback).Append(actionFallback), out var replaced);
        try
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.OfType<GenericNumericModule<ushort>>().Select(m => m.Parameter), Is.EqualTo(new[] { PID_LEVEL }));
                Assert.That(created.OfType<GenericActionModule>().Select(m => m.Parameter), Is.EqualTo(new[] { PID_ACTION }));
                Assert.That(replaced, Is.EquivalentTo(new IParameterIDModule[] { levelFallback, actionFallback }), "the fallback modules give way to the generic ones");
            }
        }
        finally
        {
            foreach (var module in created.OfType<IDisposable>())
                module.Dispose();
        }
    }
    #endregion

    /// <summary>
    /// A manufacturer specific parameter of the generated device: GET returns its value, SET changes it, encoded with its define.
    /// </summary>
    internal sealed class VendorParameterModule : AbstractParameterIDModule
    {
        private readonly MetadataJSONObjectDefine define;
        private readonly string? field;
        public object? Value { get; private set; }
        public int SetCount { get; private set; }
        public override string DisplayName => define.Name;

        public VendorParameterModule(ERDM_Parameter parameter, MetadataJSONObjectDefine define, string? field, object? value) : base($"Vendor_0x{(ushort)parameter:X4}", parameter)
        {
            this.define = define;
            this.field = field;
            Value = value;
        }

        public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
            => SupportedParameters.Contains(parameter) && (command == ERDM_Command.GET_COMMAND || command == ERDM_Command.SET_COMMAND);

        protected override RDMMessage handleRequest(RDMMessage message)
        {
            bool get = message.Command == ERDM_Command.GET_COMMAND;
            if ((get && !define.GetRequest.HasValue) || (!get && !define.SetRequest.HasValue))
                return new RDMMessage(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS) { DestUID = message.SourceUID, SourceUID = message.DestUID, Parameter = message.Parameter, Command = message.Command | ERDM_Command.RESPONSE };

            byte[] data = Array.Empty<byte>();
            if (get)
            {
                if (field is not null)
                    data = MetadataFactory.ParsePayloadToData(define, ECommandDublicate.GetResponse, new DataTreeBranch(new DataTree(field, 0, Value))).First();
                else // the pair (two uint8): only the length matters for the test, so the bytes are given here
                    data = new byte[] { 0x01, 0x02 };
            }
            else
            {
                if (field is not null)
                    Value = MetadataFactory.ParseDataToPayload(define, ECommandDublicate.SetRequest, message.ParameterData).Children[0].Value;
                SetCount++;
            }
            return new RDMMessage()
            {
                DestUID = message.SourceUID,
                SourceUID = message.DestUID,
                Parameter = message.Parameter,
                Command = message.Command | ERDM_Command.RESPONSE,
                ParameterData = data,
            };
        }
    }
}
