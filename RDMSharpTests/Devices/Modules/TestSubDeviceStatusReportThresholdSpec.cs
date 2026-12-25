using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>SUB_DEVICE_STATUS_REPORT_THRESHOLD (E1.20 10.3.5): GET and SET on a sub-device, from the generated and the controller side.</summary>
public class TestSubDeviceStatusReportThresholdSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7BA8, 0x0001);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test]
    public void TestReportsFromTheThreshold()
    {
        var uid = new UID(0x7BA8, 0x0012);
        var sub = new ModuleSpecTestDevice(uid, new SubDevice(1), new StatusMessagesModule(), new SubDeviceStatusReportThresholdModule(ERDM_Status.WARNING));
        using var root = new ModuleSpecTestRoot(uid, new IRDMDevice[] { sub });
        var module = sub.Modules.OfType<SubDeviceStatusReportThresholdModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Threshold, Is.EqualTo(ERDM_Status.WARNING));
            Assert.That(module.Reports(ERDM_Status.ADVISORY), Is.False);
            Assert.That(module.Reports(ERDM_Status.WARNING), Is.True);
            Assert.That(module.Reports(ERDM_Status.ERROR), Is.True);
            Assert.That(module.Reports(ERDM_Status.WARNING_CLEARED), Is.True, "a cleared message by the type it had");
            Assert.That(module.Reports(ERDM_Status.ADVISORY_CLEARED), Is.False);
        }
    }

    [Test]
    public void TestSetAndGetOnTheSubDevice()
    {
        var uid = new UID(0x7BA8, 0x0010);
        var sub = new ModuleSpecTestDevice(uid, new SubDevice(1), new StatusMessagesModule(), new SubDeviceStatusReportThresholdModule());
        using var root = new ModuleSpecTestRoot(uid, new IRDMDevice[] { sub });
        var module = sub.Modules.OfType<SubDeviceStatusReportThresholdModule>().Single();
        var changed = new List<string?>();
        module.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        var response = sub.ProcessRequestMessage_Internal(request(uid, PayloadTestTools.SetRequestData(ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD, ERDM_Status.ERROR), ERDM_Command.SET_COMMAND));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.SubDevice, Is.EqualTo(new SubDevice(1)), "copy of the controller sub-device");
            Assert.That(response.ParameterData, Is.Empty);
            Assert.That(module.Threshold, Is.EqualTo(ERDM_Status.ERROR));
            Assert.That(changed, Does.Contain(nameof(SubDeviceStatusReportThresholdModule.Threshold)));
        }

        response = sub.ProcessRequestMessage_Internal(request(uid, Array.Empty<byte>()));
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(ERDM_Status.ERROR));
    }

    [Test, MaxTime(120000)]
    public async Task TestRemoteSubDevice()
    {
        var uid = new UID(0x7BA9, 0x0011);
        var sub1 = new ModuleSpecTestDevice(uid, new SubDevice(1), new StatusMessagesModule(), new SubDeviceStatusReportThresholdModule());
        var sub2 = new ModuleSpecTestDevice(uid, new SubDevice(2), new StatusMessagesModule(), new SubDeviceStatusReportThresholdModule(ERDM_Status.WARNING));
        using var root = new ModuleSpecTestRoot(uid, new IRDMDevice[] { sub1, sub2 });
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.SubDevices.Count == 3, 20000);
        await Wait.UntilAsync(() => remote.SubDevices.Cast<IRDMRemoteDevice>().All(sd => sd.AllDataPulled), 20000);

        var remoteSub1 = (AbstractRemoteRDMDevice)remote.SubDevices.Single(sd => sd.Subdevice == new SubDevice(1));
        var remoteSub2 = (AbstractRemoteRDMDevice)remote.SubDevices.Single(sd => sd.Subdevice == new SubDevice(2));
        var module1 = remoteSub1.Modules.OfType<SubDeviceStatusReportThresholdModule>().Single();
        var module2 = remoteSub2.Modules.OfType<SubDeviceStatusReportThresholdModule>().Single();
        await Wait.UntilAsync(() => module1.Threshold == ERDM_Status.ADVISORY && module2.Threshold == ERDM_Status.WARNING);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module1.DisplayName, Is.EqualTo("Sub-Device Status Report Threshold"));
            Assert.That(module1.Threshold, Is.EqualTo(ERDM_Status.ADVISORY));
            Assert.That(module2.Threshold, Is.EqualTo(ERDM_Status.WARNING));
        }

        Assert.That(await module1.SetThreshold(ERDM_Status.ERROR), Is.True);
        var generated1 = sub1.Modules.OfType<SubDeviceStatusReportThresholdModule>().Single();
        Assert.That(generated1.Threshold, Is.EqualTo(ERDM_Status.ERROR));
        Assert.That(sub2.Modules.OfType<SubDeviceStatusReportThresholdModule>().Single().Threshold, Is.EqualTo(ERDM_Status.WARNING), "only the sub-device asked");
        await Wait.UntilAsync(() => module1.Threshold == ERDM_Status.ERROR);
        Assert.That(module1.Threshold, Is.EqualTo(ERDM_Status.ERROR));
    }

    private static RDMMessage request(UID uid, byte[] data, ERDM_Command command = ERDM_Command.GET_COMMAND)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD,
            SubDevice = new SubDevice(1),
            ParameterData = data,
        };
}
