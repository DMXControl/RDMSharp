using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.Devices;

/// <summary>
/// A device that gets another software (e.g. a firmware update with a restart): its DEVICE_INFO names another software version, the
/// controller reads it again from the start with the model of that software (supported parameters, modules).
/// Invented data only: manufacturer 0x7FF3 is the ESTA prototyping range.
/// </summary>
public class TestFirmwareChange
{
    private const ushort PROTOTYPE_MANUFACTURER = 0x7FF3;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private sealed class FirmwareMockDevice : AbstractMockGeneratedDevice
    {
        public override EManufacturer ManufacturerID => (EManufacturer)UID.ManufacturerID;
        public override ushort DeviceModelID => 0x0042;
        public override ERDM_ProductCategoryCoarse ProductCategoryCoarse => ERDM_ProductCategoryCoarse.CONTROL;
        public override ERDM_ProductCategoryFine ProductCategoryFine => ERDM_ProductCategoryFine.DATA_CONVERSION;
        public override bool SupportQueued => false;

        public FirmwareMockDevice(UID uid, uint softwareVersion, bool withDeviceHours)
            : base(uid, SubDevice.Root, modules(softwareVersion, withDeviceHours))
        {
        }
        private static IReadOnlyCollection<IModule> modules(uint softwareVersion, bool withDeviceHours)
        {
            var modules = new List<IModule>
            {
                new DeviceLabelModule("Firmware Test"),
                new SoftwareVersionModule(softwareVersion, $"Software {softwareVersion}"),
                new DMX_StartAddressModule(1),
                new DMX_PersonalityModule(1, new GeneratedPersonality(1, "1CH", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"))),
                new SlotsModule(),
            };
            if (withDeviceHours)
                modules.Add(new DeviceHoursModule(77));
            return modules;
        }
        protected override void OnDispose()
        {
        }
    }

    [Test, MaxTime(60000)]
    public async Task ReadAgainWithAnotherSoftwareVersion()
    {
        var uid = new UID(PROTOTYPE_MANUFACTURER, 0x00000001);
        var generated = new FirmwareMockDevice(uid, 0x00010000, withDeviceHours: false);
        try
        {
            await Wait.UntilAsync(() => generated.IsInitialized);
            using var remote = new MockDevice(uid);
            await Wait.UntilAsync(() => remote.IsInitialized && remote.AllDataPulled, 20000);
            Assert.That(remote.AllDataPulled, Is.True);
            var oldModel = remote.DeviceModel;
            Assert.That(remote.DeviceInfo.SoftwareVersionId, Is.EqualTo(0x00010000));
            Assert.That(remote.Modules.OfType<DeviceHoursModule>(), Is.Empty);

            // the device restarts with a firmware that also has DEVICE_HOURS
            generated.Dispose();
            generated = new FirmwareMockDevice(uid, 0x00020000, withDeviceHours: true);
            await Wait.UntilAsync(() => generated.IsInitialized);
            remote.RefreshSoon(ERDM_Parameter.DEVICE_INFO);

            await Wait.UntilAsync(() => remote.DeviceModel is not null && remote.DeviceModel != oldModel && remote.AllDataPulled
                && remote.Modules.OfType<DeviceHoursModule>().Any(), 30000);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(remote.DeviceInfo.SoftwareVersionId, Is.EqualTo(0x00020000));
                Assert.That(remote.DeviceModel, Is.Not.SameAs(oldModel), "the model of the new software");
                Assert.That(remote.DeviceModel!.DeviceInfo.SoftwareVersionId, Is.EqualTo(0x00020000));
                Assert.That(remote.DeviceModel.GetSupportedParameters().Select(p => p.Parameter), Does.Contain(ERDM_Parameter.DEVICE_HOURS));
                Assert.That(remote.Modules.OfType<DeviceHoursModule>().Count(), Is.EqualTo(1), "the module of the new parameter, once");
                Assert.That(remote.Modules.OfType<DeviceLabelModule>().Count(), Is.EqualTo(1), "the modules are created again, not twice");
                Assert.That(remote.GetAllParameterValues()[ERDM_Parameter.SOFTWARE_VERSION_LABEL], Is.EqualTo("Software 131072"));
            }
            await Wait.UntilAsync(() => remote.Modules.OfType<DeviceHoursModule>().Single().DeviceHours == 77);
            Assert.That(remote.Modules.OfType<DeviceHoursModule>().Single().DeviceHours, Is.EqualTo(77));
        }
        finally
        {
            generated.Dispose();
        }
    }

    [Test, MaxTime(60000)]
    public async Task SameSoftwareIsNotReadAgain()
    {
        var uid = new UID(PROTOTYPE_MANUFACTURER, 0x00000002);
        using var generated = new FirmwareMockDevice(uid, 0x00030000, withDeviceHours: false);
        await Wait.UntilAsync(() => generated.IsInitialized);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.IsInitialized && remote.AllDataPulled, 20000);
        var model = remote.DeviceModel;
        var label = remote.Modules.OfType<DeviceLabelModule>().Single();

        remote.RefreshSoon(ERDM_Parameter.DEVICE_INFO);
        await Task.Delay(1000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote.DeviceModel, Is.SameAs(model));
            Assert.That(remote.AllDataPulled, Is.True);
            Assert.That(remote.Modules.OfType<DeviceLabelModule>().Single(), Is.SameAs(label), "the modules stay");
        }
    }
}
