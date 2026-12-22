using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module.Generic;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>Behaviour of the generic modules that they once did not have.</summary>
public class TestGenericModulesKnownBugs
{
    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    /// <summary>
    /// <see cref="GenericNumericModule{T}"/>: "the value itself is the raw value of the device", the unit and prefix are given apart.
    /// The device sends 123, the define scales it by 10^-1 (12.3): the module shows 123, not the scaled value cut to its type.
    /// </summary>
    [Test, MaxTime(60000)]
    public async Task TestScaledValueIsTheRawValue()
    {
        using var device = await TestGenericModulesBehaviour.VendorDevice.CreateAsync(new UID(0x7BFE, 0x00474D10));
        var scaled = device.Module<GenericNumericModule<ushort>>(TestGenericModulesBehaviour.PID_SCALED);
        await Wait.UntilAsync(() => scaled.Value is not null);
        Assert.That(scaled.Value, Is.EqualTo((ushort)123));
    }
}
