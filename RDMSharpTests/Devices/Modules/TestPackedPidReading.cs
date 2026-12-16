using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>A remote device reads with PACKED_PID_INDEX and PACKED_PID_SUB what the device says it packs (E1.20-2025).</summary>
public class TestPackedPidReading
{
    private const ushort SUBDEVICES = 4;
    private static readonly UID DEVICE_UID = new UID(123 + (ushort)ERDM_Parameter.PACKED_PID_INDEX, 471);
    private static readonly UID DEVICE_UID_SUB = new UID(123 + (ushort)ERDM_Parameter.PACKED_PID_INDEX, 472);
    // another manufacturer: the model of a device is shared by all devices of it, with what it learned
    private static readonly UID DEVICE_UID_PLAIN = new UID(124 + (ushort)ERDM_Parameter.PACKED_PID_INDEX, 473);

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
            if (m.Command == ERDM_Command.GET_COMMAND)
                requests.Enqueue(m);
            return false;
        };
    }
    [TearDown]
    public void TearDown()
    {
        GlobalTestSetup.DropRequest = null;
    }

    private int count(UID uid, ERDM_Parameter parameter, Func<RDMMessage, bool>? where = null)
        => requests.Count(m => m.DestUID == uid && m.Parameter == parameter && (where?.Invoke(m) ?? true));

    [Test, MaxTime(90000)]
    public async Task TestSensorsAreReadPacked()
    {
        using var generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new PackedPidModule(), new SupportedParametersEnhancedModule() });
        using var remote = new MockDevice(DEVICE_UID);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        await Wait.UntilAsync(() => remote.Sensors.Count == generated.Sensors.Count && remote.Sensors.Values.All(s => s.Description is not null));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote.DeviceModel.CanReadPacked(ERDM_Parameter.PACKED_PID_INDEX, ERDM_Parameter.SENSOR_DEFINITION), Is.True);
            Assert.That(remote.DeviceModel.CanReadPacked(ERDM_Parameter.PACKED_PID_INDEX, ERDM_Parameter.DEVICE_LABEL), Is.False, "no index");
            Assert.That(count(DEVICE_UID, ERDM_Parameter.PACKED_PID_INDEX), Is.GreaterThan(0));
            Assert.That(count(DEVICE_UID, ERDM_Parameter.SENSOR_DEFINITION), Is.Zero, "the definitions came packed");
            foreach (var sensor in generated.Sensors.Values)
            {
                Assert.That(remote.Sensors[sensor.SensorId].Description, Is.EqualTo(sensor.Description));
                Assert.That(remote.Sensors[sensor.SensorId].PresentValue, Is.EqualTo(sensor.PresentValue));
            }
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestWithoutEnhancedFlagsNothingIsPacked()
    {
        using var generated = new MockGeneratedDevice1(DEVICE_UID_PLAIN, new IModule[] { new PackedPidModule() });
        using var remote = new MockDevice(DEVICE_UID_PLAIN);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        await Wait.UntilAsync(() => remote.Sensors.Count == generated.Sensors.Count);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(count(DEVICE_UID_PLAIN, ERDM_Parameter.PACKED_PID_INDEX), Is.Zero, "the device does not say what it packs");
            Assert.That(count(DEVICE_UID_PLAIN, ERDM_Parameter.SENSOR_DEFINITION), Is.EqualTo(generated.Sensors.Count));
        }
    }

    [Test, MaxTime(120000)]
    public async Task TestSubDevicesAreReadPacked()
    {
        using var generated = new MockGeneratedDeviceWithSubDeviceMaster1(DEVICE_UID_SUB, SUBDEVICES, new PackedPidModule(), new SupportedParametersEnhancedModule());
        var subs = generated.SubDevices.OfType<AbstractGeneratedRDMDevice>().Where(d => !d.Subdevice.IsRoot).ToArray();
        for (int k = 0; k < subs.Length; k++)
            subs[k].DMXAddress = (ushort)(100 + k);

        using var remote = new MockDevice(DEVICE_UID_SUB);
        await Wait.UntilAsync(() => remote.SubDevices.Count == SUBDEVICES + 1);
        await Wait.UntilAsync(() => remote.SubDevices.Cast<IRDMRemoteDevice>().All(sd => sd.AllDataPulled));

        int singles = count(DEVICE_UID_SUB, ERDM_Parameter.DMX_START_ADDRESS, m => !m.SubDevice.IsRoot);
        int packed = count(DEVICE_UID_SUB, ERDM_Parameter.PACKED_PID_SUB, m => m.ParameterData?.Length == 8 && m.ParameterData[0] == 0x00 && m.ParameterData[1] == 0xF0);
        TestContext.Out.WriteLine($"DMX_START_ADDRESS to sub devices: {singles}, PACKED_PID_SUB of it: {packed}");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(packed, Is.GreaterThan(0));
            Assert.That(singles, Is.LessThan(SUBDEVICES), "the sub devices are read through their root");
            foreach (var sub in subs)
            {
                var rem = (AbstractRemoteRDMDevice)remote.SubDevices.First(sd => sd.Subdevice == sub.Subdevice);
                Assert.That(rem.GetAllParameterValues()[ERDM_Parameter.DMX_START_ADDRESS], Is.EqualTo(sub.DMXAddress), $"sub device {sub.Subdevice.ID}");
            }
        }
    }
}
