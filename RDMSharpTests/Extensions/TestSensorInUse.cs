using RDMSharp.Extensions;
using RDMSharp.Extensions.SupportedParametersExtension;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.Extensions;

/// <summary>The extension of a manufacturer tells whether its device uses what a sensor measures (<see cref="ISupportedParametersExtension.IsSensorInUse"/>).</summary>
public class TestSensorInUse
{
    private const EManufacturer MANUFACTURER = (EManufacturer)0x7FFD;

    /// <summary>Found by the ExtensionsManager in the loaded assemblies; its manufacturer is used by no other test.</summary>
    public sealed class SensorExtension : ISupportedParametersExtension
    {
        public string Key => "TestSensorInUseExtension";
        public EManufacturer Manufacturer => MANUFACTURER;
        public ERDM_Parameter[] BlueprintModelParameters => Array.Empty<ERDM_Parameter>();
        public ERDM_Parameter[] BlueprintModelPersonalityParameters => Array.Empty<ERDM_Parameter>();
        public ERDM_Parameter[] ManufacturerInternalParameters => Array.Empty<ERDM_Parameter>();
        public Task RegisterAddSupportedParametersHandler(IRDMDeviceModel deviceModel, Func<ERDM_Parameter[], Task> handler) => Task.CompletedTask;

        public bool TryGetParameterName(ERDM_Parameter parameter, out string name)
        {
            name = string.Empty;
            return false;
        }
        public bool TryGetParameterUpdateTimeMilliseconds(ERDM_Parameter parameter, out int milliseconds)
        {
            milliseconds = -1;
            return false;
        }

        public bool IsSensorInUse(AbstractRDMDevice device, Sensor sensor) => sensor.Description switch
        {
            "Unused" => !AbstractSupportedParametersExtension.IsOff(device, ERDM_Parameter.IDENTIFY_DEVICE),
            "Fails" => throw new InvalidOperationException("must not reach the caller"),
            _ => true,
        };
    }

    private static Sensor sensor(string? description)
        => description is null ? new(0) : new(0, 0, ERDM_SensorType.OTHER, ERDM_SensorUnit.NONE, ERDM_UnitPrefix.NONE, description, 0, 100, 60, 100);

    [Test]
    public void TestTheExtensionOfTheManufacturerTells()
    {
        ExtensionsManager.Instance.RegisterSupportedParametersExtension(new SensorExtension());
        using var device = new MockGeneratedDevice1(new UID((ushort)MANUFACTURER, 1));
        using var other = new MockGeneratedDevice1(new UID(0x7FFC, 1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(device.IsSensorInUse(sensor("Unused")), Is.False);
            Assert.That(device.IsSensorInUse(sensor("Temperature")), Is.True);
            Assert.That(device.IsSensorInUse(sensor("Fails")), Is.True, "an extension that fails tells nothing");
            Assert.That(other.IsSensorInUse(sensor("Unused")), Is.True, "another manufacturer");
        }
    }

    [TestCase("Wireless Signal State", true)]
    [TestCase("Wireless Signal Strength", true)]
    [TestCase("CRMX Signal quality", true)]
    [TestCase("Wireless Paired", false)]
    [TestCase("Signal quality", false)]
    [TestCase("Ambient Temperature", false)]
    [TestCase(null, false)]
    public void TestWirelessSignalByItsDescription(string? description, bool expected)
        => Assert.That(AbstractSupportedParametersExtension.IsWirelessSignal(sensor(description)), Is.EqualTo(expected));

    [Test]
    public void TestOffOnlyWhenTheDeviceToldIt()
    {
        using var device = new MockGeneratedDevice1(new UID(0x7FFC, 2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AbstractSupportedParametersExtension.IsOff(device, ERDM_Parameter.IDENTIFY_DEVICE), Is.True, "false");
            Assert.That(AbstractSupportedParametersExtension.IsOff(device, ERDM_Parameter.DMX_START_ADDRESS), Is.False, "not 0");
            Assert.That(AbstractSupportedParametersExtension.IsOff(device, (ERDM_Parameter)0x9010), Is.False, "not told");
        }
    }
}
