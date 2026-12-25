using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The fixture ID (<see cref="IFixtureIdModule"/>): a parameter of the manufacturer (<see cref="AbstractFixtureIdModule{T}"/>) or, as
/// fallback, DEVICE_UNIT_NUMBER.
/// </summary>
public class TestFixtureIdModule
{
    private static UID uid(int offset) => new UID((ushort)(0x7E10 + offset), 0x00F1D000u + (uint)offset);

    /// <summary>A fixture ID 1-9999 (kept in DEVICE_UNIT_NUMBER here: the test needs a parameter with a define).</summary>
    private sealed class FixtureIdModule : AbstractFixtureIdModule<uint>
    {
        public FixtureIdModule(uint fixtureId) : base(fixtureId, ERDM_Parameter.DEVICE_UNIT_NUMBER, 1, 9999) { }
        public FixtureIdModule(AbstractRemoteRDMDevice remoteDevice) : base(remoteDevice, ERDM_Parameter.DEVICE_UNIT_NUMBER, 1, 9999) { }
    }

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [Test]
    public void TheModuleTellsItsLimits()
    {
        IFixtureIdModule module = new FixtureIdModule(12);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Name, Is.EqualTo(AbstractFixtureIdModule<uint>.ModuleName), "every fixture ID has the same name");
            Assert.That(((AbstractParameterIDModule)module).DisplayName, Is.EqualTo("Fixture ID"));
            Assert.That(module.MinFixtureId, Is.EqualTo(1));
            Assert.That(module.MaxFixtureId, Is.EqualTo(9999));
            Assert.That(module.UnassignedFixtureId, Is.Null);
            Assert.That(module.IsFallback, Is.False);
        }
    }

    [Test]
    public void TheUnitNumberIsTheFallback()
    {
        IFixtureIdModule module = new DeviceUnitNumberModule(5);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.IsFallback, Is.True);
            Assert.That(module, Is.InstanceOf<AbstractFixtureIdModule<uint>>(), "a fixture ID parameter like the ones of the manufacturers");
            Assert.That(module.Name, Is.EqualTo("DeviceUnitNumber"), "keeps its own name");
            Assert.That(((AbstractParameterIDModule)module).DisplayName, Is.EqualTo("Device Unit Number"));
            Assert.That(module.UnassignedFixtureId, Is.Zero, "0 is un-set (E1.37-5 4.15)");
            Assert.That(module.MaxFixtureId, Is.EqualTo(uint.MaxValue));
        }
    }

    [Test, MaxTime(60000)]
    public async Task AControllerReadsAndSetsTheFixtureId()
    {
        var deviceUid = uid(0);
        using var generated = new MockGeneratedDevice1(deviceUid, new IModule[] { new FixtureIdModule(17) });
        var generatedModule = generated.Modules.OfType<FixtureIdModule>().Single();
        using var remote = new MockDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        // the module of a manufacturer comes from its extension: here made for the remote device by hand
        using var module = new FixtureIdModule(remote);
        await Wait.UntilAsync(() => module.FixtureId == 17);
        Assert.That(module.FixtureId, Is.EqualTo(17));

        Assert.That(await module.SetFixtureId(10000), Is.False, "out of range: not sent");
        Assert.That(generatedModule.FixtureId, Is.EqualTo(17));

        Assert.That(await module.SetFixtureId(4711), Is.True);
        await Wait.UntilAsync(() => generatedModule.FixtureId == 4711 && module.FixtureId == 4711);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generatedModule.FixtureId, Is.EqualTo(4711));
            Assert.That(module.FixtureId, Is.EqualTo(4711));
        }
    }

    [Test, MaxTime(60000)]
    public async Task AControllerSetsTheUnitNumberAsFixtureId()
    {
        var deviceUid = uid(1);
        using var generated = new MockGeneratedDevice1(deviceUid, new IModule[] { new DeviceUnitNumberModule(3) });
        var generatedModule = generated.Modules.OfType<DeviceUnitNumberModule>().Single();
        using var remote = new MockDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.Modules.OfType<IFixtureIdModule>().Any(m => m.FixtureId == 3));
        IFixtureIdModule module = remote.Modules.OfType<DeviceUnitNumberModule>().Single();

        Assert.That(await module.SetFixtureId(99), Is.True);
        await Wait.UntilAsync(() => generatedModule.DeviceUnitNumber == 99 && module.FixtureId == 99);
        Assert.That(module.FixtureId, Is.EqualTo(99));
    }
}
