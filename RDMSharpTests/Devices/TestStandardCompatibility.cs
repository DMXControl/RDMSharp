using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices;

/// <summary>
/// Devices of the old standard (E1.20-2010, no E1.20-2025 parameters) and of the new one, each read by the controller: the old ones get
/// nothing of the new standard, both are read completely, and of several devices of one model (manufacturer, model, software) the
/// parameters of the model (blueprint) are read only once.
/// </summary>
public class TestStandardCompatibility
{
    private const string LABEL = "Bühne Süd";

    /// <summary>The parameters of E1.20-2025 a device of the old standard does not know.</summary>
    private static readonly ERDM_Parameter[] NEW_PARAMETERS =
    {
        ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE, ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED, ERDM_Parameter.CONTROLLER_FLAG_SUPPORT,
        ERDM_Parameter.NACK_DESCRIPTION, ERDM_Parameter.PACKED_PID_SUB, ERDM_Parameter.PACKED_PID_INDEX, ERDM_Parameter.ENUM_LABEL,
    };
    private static readonly ERDM_Parameter[] BLUEPRINT = Constants.BLUEPRINT_MODEL_PARAMETERS.Concat(Constants.BLUEPRINT_MODEL_PERSONALITY_PARAMETERS).ToArray();

    private readonly ConcurrentQueue<RDMMessage> requests = new();

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }
    [SetUp]
    public void Setup()
    {
        requests.Clear();
        GlobalTestSetup.DropRequest = m =>
        {
            if (!m.Command.HasFlag(ERDM_Command.RESPONSE) && m.Command != ERDM_Command.DISCOVERY_COMMAND)
                requests.Enqueue(m);
            return false;
        };
    }
    [TearDown]
    public void TearDown()
    {
        GlobalTestSetup.DropRequest = null;
    }

    private static IModule[] newStandardModules() => new IModule[]
    {
        new SupportedParametersEnhancedModule(),
        new ControllerFlagSupportModule(unicode: true, hiResAckTimer: true),
        new PackedPidModule(),
        new QueuedMessageSensorSubscribeModule(),
    };

    /// <summary>The parameter a request is about: the packed one for PACKED_PID_SUB / PACKED_PID_INDEX.</summary>
    private static ERDM_Parameter about(RDMMessage m)
        => (m.Parameter == ERDM_Parameter.PACKED_PID_SUB || m.Parameter == ERDM_Parameter.PACKED_PID_INDEX) && m.ParameterData?.Length >= 2
            ? (ERDM_Parameter)(ushort)((m.ParameterData[0] << 8) | m.ParameterData[1])
            : m.Parameter;

    private async Task<(MockGeneratedDevice1[] generated, MockDevice[] remote)> start(ushort manufacturer, int count, bool newStandard)
    {
        var generated = new MockGeneratedDevice1[count];
        var remote = new MockDevice[count];
        for (int k = 0; k < count; k++)
        {
            var uid = new UID(manufacturer, (uint)(600 + k));
            generated[k] = new MockGeneratedDevice1(uid, newStandard ? newStandardModules() : null);
            generated[k].Modules.OfType<DeviceLabelModule>().Single().DeviceLabel = LABEL;
        }
        // all at once, as found by a discovery
        for (int k = 0; k < count; k++)
            remote[k] = new MockDevice(generated[k].UID);
        await Wait.UntilAsync(() => remote.All(r => r.AllDataPulled));
        await Wait.UntilAsync(() => remote.All(r => r.Sensors.Count == generated[0].Sensors.Count && r.Sensors.Values.All(s => s.Description is not null)));
        return (generated, remote);
    }

    private void assertReadCompletely(MockGeneratedDevice1 generated, MockDevice remote, string label)
    {
        var values = remote.GetAllParameterValues();
        Assert.That(values[ERDM_Parameter.DEVICE_LABEL], Is.EqualTo(label), $"{remote.UID}");
        Assert.That(remote.DeviceModel.GetSupportedParameters().Select(p => p.Parameter), Is.SupersetOf(new[] { ERDM_Parameter.SENSOR_DEFINITION, ERDM_Parameter.DEVICE_LABEL }));
        foreach (var sensor in generated.Sensors.Values)
        {
            Assert.That(remote.Sensors[sensor.SensorId].Description, Is.EqualTo(sensor.Description), $"{remote.UID} sensor {sensor.SensorId}");
            Assert.That(remote.Sensors[sensor.SensorId].PresentValue, Is.EqualTo(sensor.PresentValue), $"{remote.UID} sensor {sensor.SensorId}");
        }
        Assert.That(remote.PersonalityModel?.Slots, Has.Count.EqualTo(generated.Personalities.First(p => p.ID == generated.CurrentPersonalityId).SlotCount), $"{remote.UID} slots");
    }

    private void assertBlueprintReadOnce(MockDevice[] remote)
    {
        var uids = remote.Select(r => r.UID).ToHashSet();
        var ofTheseDevices = requests.Where(m => uids.Contains(m.DestUID) && m.Command == ERDM_Command.GET_COMMAND).ToArray();
        Assert.That(remote.Select(r => r.DeviceModel).Distinct().Count(), Is.EqualTo(1), "one model for all devices of it");
        Assert.That(ofTheseDevices.Count(m => about(m) == ERDM_Parameter.SENSOR_DEFINITION), Is.GreaterThan(0), "the test sees the requests");
        foreach (var parameter in BLUEPRINT)
        {
            var askedDevices = ofTheseDevices.Where(m => about(m) == parameter).Select(m => m.DestUID).Distinct().ToArray();
            Assert.That(askedDevices, Has.Length.LessThanOrEqualTo(1), $"{parameter} is a parameter of the model: asked of {string.Join(", ", askedDevices)}");
        }
    }

    [Test, MaxTime(120000)]
    public async Task TestOldStandardDevices()
    {
        var (generated, remote) = await start(0x0A51, 3, newStandard: false);
        try
        {
            var uids = remote.Select(r => r.UID).ToHashSet();
            var toThem = requests.Where(m => uids.Contains(m.DestUID)).ToArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(toThem.Where(m => NEW_PARAMETERS.Contains(m.Parameter)).Select(m => m.Parameter).Distinct(), Is.Empty, "nothing of the new standard is asked");
                Assert.That(toThem.Select(m => m.ControllerFlags_or_MessageCounter).Distinct(), Is.EqualTo(new byte[] { 0 }), "no flags of the controller (the field is 0 as in E1.20-2010)");
                for (int k = 0; k < generated.Length; k++)
                    assertReadCompletely(generated[k], remote[k], "Buhne Sud");
                assertBlueprintReadOnce(remote);
            }
        }
        finally
        {
            foreach (var r in remote) r.Dispose();
            foreach (var g in generated) g.Dispose();
        }
    }

    [Test, MaxTime(120000)]
    public async Task TestNewStandardDevices()
    {
        var (generated, remote) = await start(0x0A52, 3, newStandard: true);
        try
        {
            var uids = remote.Select(r => r.UID).ToHashSet();
            var toThem = requests.Where(m => uids.Contains(m.DestUID)).ToArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(toThem.Count(m => m.Parameter == ERDM_Parameter.PACKED_PID_INDEX), Is.GreaterThan(0), "read packed");
                Assert.That(toThem.Count(m => m.Parameter == ERDM_Parameter.SENSOR_DEFINITION), Is.Zero, "the definitions came packed");
                Assert.That(toThem.Select(m => m.ControllerFlags_or_MessageCounter).Distinct(),
                    Is.SubsetOf(new byte[] { 0, (byte)(ERDM_ControllerFlags.Unicode | ERDM_ControllerFlags.HiResAckTimerSupport) }), "no flags before the model knows them, then both");
                Assert.That(toThem.Count(m => m.ControllerFlags_or_MessageCounter != 0), Is.GreaterThan(0));
                for (int k = 0; k < generated.Length; k++)
                    assertReadCompletely(generated[k], remote[k], LABEL);
                assertBlueprintReadOnce(remote);
            }
        }
        finally
        {
            foreach (var r in remote) r.Dispose();
            foreach (var g in generated) g.Dispose();
        }
    }

    [Test, MaxTime(120000)]
    public async Task TestOldAndNewTogether()
    {
        var oldTask = start(0x0A53, 2, newStandard: false);
        var newTask = start(0x0A54, 2, newStandard: true);
        var (oldGenerated, oldRemote) = await oldTask;
        var (newGenerated, newRemote) = await newTask;
        try
        {
            var oldUids = oldRemote.Select(r => r.UID).ToHashSet();
            var toOld = requests.Where(m => oldUids.Contains(m.DestUID)).ToArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(toOld.Where(m => NEW_PARAMETERS.Contains(m.Parameter)), Is.Empty, "the new devices do not make the old ones be asked for the new parameters");
                Assert.That(toOld.Where(m => m.ControllerFlags_or_MessageCounter != 0), Is.Empty);
                for (int k = 0; k < oldGenerated.Length; k++)
                    assertReadCompletely(oldGenerated[k], oldRemote[k], "Buhne Sud");
                for (int k = 0; k < newGenerated.Length; k++)
                    assertReadCompletely(newGenerated[k], newRemote[k], LABEL);
                Assert.That(oldRemote[0].DeviceModel, Is.Not.SameAs(newRemote[0].DeviceModel));
                assertBlueprintReadOnce(oldRemote);
                assertBlueprintReadOnce(newRemote);
            }
        }
        finally
        {
            foreach (var r in oldRemote.Concat(newRemote)) r.Dispose();
            foreach (var g in oldGenerated.Concat(newGenerated)) g.Dispose();
        }
    }
}
