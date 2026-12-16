using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON.OneOfTypes;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>The flags of the controller (E1.20-2025): set only towards a device that understands them; a device answers by them.</summary>
public class TestControllerFlags
{
    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, 481);
    private static readonly UID DEVICE_UID = new UID(123 + (ushort)ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, 482);
    private static readonly UID DEVICE_UID_PLAIN = new UID(124 + (ushort)ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, 483);
    private const string LABEL = "Bühne Süd";

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }
    [TearDown]
    public void TearDown()
    {
        GlobalTestSetup.DropRequest = null;
    }

    [Test]
    public void TestToAscii()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Tools.ToAscii("Bühne Ä é ß"), Is.EqualTo("Buhne A e ?"));
            Assert.That(Tools.ToAscii("plain"), Is.EqualTo("plain"));
            Assert.That(Tools.ToAscii(string.Empty), Is.Empty);
            Assert.That((byte)ERDM_ControllerFlags.None, Is.Zero);
        }
    }

    [Test]
    public void TestGeneratedAnswersByTheFlags()
    {
        using var generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new ControllerFlagSupportModule(unicode: true, hiResAckTimer: false) });
        generated.Modules.OfType<DeviceLabelModule>().Single().DeviceLabel = LABEL;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(label(generated, ERDM_ControllerFlags.None), Is.EqualTo("Buhne Sud"), "a controller without the Unicode flag gets ASCII");
            Assert.That(label(generated, ERDM_ControllerFlags.Unicode), Is.EqualTo(LABEL));
        }

        using var ascii = new MockGeneratedDevice1(DEVICE_UID_PLAIN, new IModule[] { new ControllerFlagSupportModule(unicode: false, hiResAckTimer: false) });
        ascii.Modules.OfType<DeviceLabelModule>().Single().DeviceLabel = LABEL;
        Assert.That(label(ascii, ERDM_ControllerFlags.Unicode), Is.EqualTo("Buhne Sud"), "the device does not send UTF-8 at all");
    }

    [Test]
    public void TestGeneratedWithoutModuleSendsAscii()
    {
        using var generated = new MockGeneratedDevice1(DEVICE_UID_PLAIN);
        generated.Modules.OfType<DeviceLabelModule>().Single().DeviceLabel = LABEL;
        Assert.That(label(generated, ERDM_ControllerFlags.Unicode), Is.EqualTo("Buhne Sud"), "a device that does not tell sends ASCII, as the define says");
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteSetsTheFlagsTheDeviceUnderstands()
    {
        var flags = new ConcurrentQueue<(UID, ERDM_Parameter, byte)>();
        GlobalTestSetup.DropRequest = m =>
        {
            if ((m.DestUID == DEVICE_UID || m.DestUID == DEVICE_UID_PLAIN) && !m.Command.HasFlag(ERDM_Command.RESPONSE))
                flags.Enqueue((m.DestUID, m.Parameter, m.ControllerFlags_or_MessageCounter));
            return false;
        };
        using var generated = new MockGeneratedDevice1(DEVICE_UID, new IModule[] { new ControllerFlagSupportModule(unicode: true, hiResAckTimer: false) });
        generated.Modules.OfType<DeviceLabelModule>().Single().DeviceLabel = LABEL;
        using var remote = new MockDevice(DEVICE_UID);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        await Wait.UntilAsync(() => Equals(remote.GetAllParameterValues().GetValueOrDefault(ERDM_Parameter.DEVICE_LABEL), LABEL));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(flags.Where(f => f.Item1 == DEVICE_UID).Select(f => f.Item3), Is.All.EqualTo((byte)0).Or.EqualTo((byte)ERDM_ControllerFlags.Unicode), "no flag the device does not understand");
            Assert.That(flags.Where(f => f.Item1 == DEVICE_UID && f.Item2 == ERDM_Parameter.DEVICE_LABEL).Select(f => f.Item3), Has.Some.EqualTo((byte)ERDM_ControllerFlags.Unicode));
            Assert.That(remote.GetAllParameterValues()[ERDM_Parameter.DEVICE_LABEL], Is.EqualTo(LABEL), "read in UTF-8");
        }

        using var plain = new MockGeneratedDevice1(DEVICE_UID_PLAIN);
        using var remotePlain = new MockDevice(DEVICE_UID_PLAIN);
        await Wait.UntilAsync(() => remotePlain.AllDataPulled);
        Assert.That(flags.Where(f => f.Item1 == DEVICE_UID_PLAIN).Select(f => f.Item3), Is.Not.Empty.And.All.Zero, "a device that does not tell gets no flags");
    }

    private static string? label(MockGeneratedDevice1 device, ERDM_ControllerFlags flags)
    {
        var response = device.ProcessRequestMessage_Internal(new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = device.UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.DEVICE_LABEL,
            SubDevice = SubDevice.Root,
            ControllerFlags_or_MessageCounter = (byte)flags,
        });
        Assert.That(response, Is.Not.Null);
        // read as the controller that sent the flags reads it
        using var scope = StringType.UnicodeScope(flags.HasFlag(ERDM_ControllerFlags.Unicode));
        return response!.Value as string;
    }
}
