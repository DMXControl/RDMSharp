using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>QUEUED_MESSAGE_SENSOR_SUBSCRIBE (E1.20-2025) together with the sensors: what is queued and what is polled.</summary>
public class TestQueuedMessageSensorSubscribe
{
    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE, 461);
    private static readonly UID DEVICE_UID = new UID(123 + (ushort)ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE, 462);

    private MockGeneratedDevice1? generated;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    [Test]
    public void TestGeneratedTakesOnlyItsOwnSensors()
    {
        generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new QueuedMessageSensorSubscribeModule(3, 1, 9) });
        Assert.That(request(ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE).Value, Is.EqualTo(new byte[] { 1, 3 }), "sorted, 9 is no sensor of the device");
        generated.Dispose();

        generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new QueuedMessageSensorSubscribeModule() });
        Assert.That(request(ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE).Value, Is.EqualTo(new byte[] { 0, 1, 2, 3, 4 }), "without numbers: all sensors");
    }

    [Test]
    public void TestGeneratedQueuesOnlySubscribedSensors()
    {
        generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new QueuedMessageSensorSubscribeModule(1) });
        Assert.That(drainQueue(), Is.Empty, "nothing changed yet");

        generated.Sensors[0].UpdateValue(new RDMSensorValue(0, 3100));
        generated.Sensors[1].UpdateValue(new RDMSensorValue(1, 8100));
        Assert.That(drainQueue(), Is.EqualTo(new byte[] { 1 }), "only the subscribed sensor comes by queued messages");
    }

    [Test]
    public void TestGeneratedWithoutModuleQueuesAllSensors()
    {
        generated = new MockGeneratedDevice1(DEVICE_UID);
        Assert.That(drainQueue(), Is.Empty);

        generated.Sensors[0].UpdateValue(new RDMSensorValue(0, 3100));
        generated.Sensors[1].UpdateValue(new RDMSensorValue(1, 8100));
        Assert.That(drainQueue(), Is.EquivalentTo(new byte[] { 0, 1 }), "as before: every sensor");
    }

    [Test, MaxTime(60000)]
    public async Task TestRemotePollsSubscribedSensorsSeldom()
    {
        generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new QueuedMessageSensorSubscribeModule(1) });
        var polled = new ConcurrentDictionary<byte, int>();
        bool counting = false;
        GlobalTestSetup.DropRequest = m =>
        {
            if (counting && m.DestUID == DEVICE_UID && m.Command == ERDM_Command.GET_COMMAND && m.Parameter == ERDM_Parameter.SENSOR_VALUE && m.ParameterData?.Length == 1)
                polled.AddOrUpdate(m.ParameterData[0], 1, (_, c) => c + 1);
            return false;
        };
        try
        {
            using MockDevice mockDevice = new MockDevice(DEVICE_UID);
            await Wait.UntilAsync(() => mockDevice.AllDataPulled);
            var subscribe = mockDevice.Modules.OfType<QueuedMessageSensorSubscribeModule>().Single();
            await Wait.UntilAsync(() => subscribe.Sensors.Length == 1);
            Assert.That(subscribe.IsSubscribed(1), Is.True);
            Assert.That(subscribe.IsSubscribed(0), Is.False);

            counting = true;
            await Wait.UntilAsync(() => polled.GetValueOrDefault((byte)0) >= 3);
            Assert.That(polled.GetValueOrDefault((byte)1), Is.LessThanOrEqualTo(1), "polled only as a fallback");

            // its value still arrives, by a queued message
            generated.Sensors[1].UpdateValue(new RDMSensorValue(1, 8765));
            await Wait.UntilAsync(() => mockDevice.Sensors.TryGetValue(1, out var s) && s.PresentValue == 8765);
            Assert.That(mockDevice.Sensors[1].PresentValue, Is.EqualTo(8765));
        }
        finally
        {
            GlobalTestSetup.DropRequest = null;
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteKeepsAQueuedSensorValueByItsSensor()
    {
        generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new QueuedMessageSensorSubscribeModule(1) });
        using MockDevice mockDevice = new MockDevice(DEVICE_UID);
        await Wait.UntilAsync(() => mockDevice.AllDataPulled);

        generated.Sensors[1].UpdateValue(new RDMSensorValue(1, 4321));
        await Wait.UntilAsync(() => mockDevice.Sensors.TryGetValue(1, out var s) && s.PresentValue == 4321);

        // the queued value is the entry of its sensor, it does not replace the values of the others
        Assert.That(mockDevice.ParameterValues.TryGetValue(ERDM_Parameter.SENSOR_VALUE, out object? cached), Is.True);
        Assert.That(cached, Is.InstanceOf<ConcurrentDictionary<object, object>>());
        var values = (ConcurrentDictionary<object, object>)cached!;
        Assert.That(values.Count, Is.EqualTo(5), "every sensor keeps its value");
        Assert.That(values.Values.OfType<RDMSensorValue>().Single(v => v.SensorId == 1).PresentValue, Is.EqualTo(4321));
    }

    /// <summary>The sensors of the SENSOR_VALUE messages in the queue, until it is empty.</summary>
    private byte[] drainQueue()
    {
        var sensors = new List<byte>();
        for (int i = 0; i < 100; i++)
        {
            var response = request(ERDM_Parameter.QUEUED_MESSAGE, new byte[] { (byte)ERDM_Status.ADVISORY });
            if (response.Parameter == ERDM_Parameter.SENSOR_VALUE && response.Value is RDMSensorValue value)
                sensors.Add(value.SensorId);
            if (response.MessageCounter == 0 && response.Parameter == ERDM_Parameter.STATUS_MESSAGES)
                break;
        }
        return sensors.ToArray();
    }

    private RDMMessage request(ERDM_Parameter parameter, byte[]? data = null)
    {
        var response = generated!.ProcessRequestMessage_Internal(new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVICE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data ?? Array.Empty<byte>(),
        });
        Assert.That(response, Is.Not.Null);
        return response!;
    }
}
