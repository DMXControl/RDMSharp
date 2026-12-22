using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// A small generated device for the tests of single modules: the basic modules and the modules of the test, no sensors or status
/// messages unless the test brings them. With <see cref="SubDevice.Root"/> a device without sub-devices, otherwise one sub-device alone.
/// </summary>
internal sealed class ModuleSpecTestDevice : MockGeneratedDeviceWithSubDevice1
{
    public static readonly GeneratedPersonality OneChannel = new GeneratedPersonality(1, "1CH", new Slot(0, ERDM_SlotCategory.INTENSITY, "Dimmer"));

    public ModuleSpecTestDevice(UID uid, SubDevice subDevice, params IModule[] modules) : base(uid, subDevice, BaseModules(modules, withPersonality: !modules.OfType<DMX_PersonalityModule>().Any()))
    {
    }

    public override bool SupportQueued => true;

    internal static IModule[] BaseModules(IModule[] modules, bool withPersonality)
    {
        var list = new List<IModule> {
            new DeviceLabelModule("Spec Test Device"),
            new ManufacturerLabelModule("Spec Test Manufacturer"),
            new DeviceModelDescriptionModule("Spec Test Model"),
            new SoftwareVersionModule(1, "Spec Test Software"),
            new DMX_StartAddressModule(1) };
        // the personality before the slots: the slots module reads the current personality when it is added
        if (withPersonality)
            list.Add(new DMX_PersonalityModule(1, OneChannel));
        list.AddRange(modules.OfType<DMX_PersonalityModule>());
        list.Add(new SlotsModule());
        list.AddRange(modules.Where(m => m is not DMX_PersonalityModule));
        return list.ToArray();
    }
}

/// <summary>A root device with sub-devices of its own (each built by the test).</summary>
internal sealed class ModuleSpecTestRoot : AbstractMockGeneratedDevice
{
    public override EManufacturer ManufacturerID => (EManufacturer)UID.ManufacturerID;
    public override ushort DeviceModelID => 50;
    public override ERDM_ProductCategoryCoarse ProductCategoryCoarse => ERDM_ProductCategoryCoarse.DIMMER;
    public override ERDM_ProductCategoryFine ProductCategoryFine => ERDM_ProductCategoryFine.DIMMER_CS_LED;
    public override bool SupportQueued => true;

    public ModuleSpecTestRoot(UID uid, IRDMDevice[] subDevices, params IModule[] modules)
        : base(uid, subDevices, ModuleSpecTestDevice.BaseModules(modules, withPersonality: true))
    {
    }

    protected override void OnDispose()
    {
    }
}

/// <summary>A sensor whose values a test sets.</summary>
internal sealed class ModuleSpecTestSensor : Sensor
{
    public ModuleSpecTestSensor(byte sensorId, short initValue, bool lowestHighest = true, bool recorded = true,
        ERDM_SensorType type = ERDM_SensorType.TEMPERATURE, ERDM_SensorUnit unit = ERDM_SensorUnit.CENTIGRADE,
        RDMSensorUnitCustomDefine? customUnit = null, RDMSensorTypeCustomDefine? customType = null)
        : base(sensorId, initValue, type, unit, ERDM_UnitPrefix.NONE, $"Spec Sensor {sensorId}", -100, 200, 0, 100, lowestHighest, recorded, customUnit, customType)
    {
    }

    public void Update(short value) => UpdateValue(value);
}
