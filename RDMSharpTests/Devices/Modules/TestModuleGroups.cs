using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// <see cref="ModuleGroup"/>: the module of an ESTA parameter and the ones of the manufacturers for the same thing implement one
/// interface, and it gives the value of all of them in the same way.
/// </summary>
public class TestModuleGroups
{
    [TestCase(typeof(CurveModule), typeof(ICurveModule))]
    [TestCase(typeof(ModulationFrequencyModule), typeof(IModulationFrequencyModule))]
    [TestCase(typeof(OutputResponseTimeModule), typeof(IOutputResponseTimeModule))]
    [TestCase(typeof(DMXFailModeModule), typeof(IDMXFailModeModule))]
    [TestCase(typeof(DMXStartupModeModule), typeof(IDMXStartupModeModule))]
    [TestCase(typeof(DisplayLevelModule), typeof(IDisplayLevelModule))]
    [TestCase(typeof(DisplayInvertModule), typeof(IDisplayInvertModule))]
    [TestCase(typeof(PanInvertModule), typeof(IPanInvertModule))]
    [TestCase(typeof(TiltInvertModule), typeof(ITiltInvertModule))]
    [TestCase(typeof(LockModule), typeof(ILockModule))]
    public void TestGroupHasTheNameOfTheEstaModule(Type module, Type group)
    {
        var name = module.GetField("_moduleName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetRawConstantValue();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ModuleGroup.Of(module)!.Interface, Is.EqualTo(group));
            Assert.That(ModuleGroup.Of(module)!.Name, Is.EqualTo(name));
            Assert.That(ModuleGroup.Of(group), Is.Not.Null);
        }
    }

    [Test]
    public async Task TestValuesThroughTheInterfaces()
    {
        await MetadataFactory.AwaitInitialize();
        var frequency = new ModulationFrequencyModule(1, new RDMModulationFrequencyDescription(1, 1200, "Fast"), new RDMModulationFrequencyDescription(2, null, "15 kHz"), new RDMModulationFrequencyDescription(3, null, "Silent"));
        var lockModule = new LockModule(0, null, new RDMLockStateDescription(1, "Menu"));
        using var device = new ModuleSpecTestDevice(new UID(0x7C70, 1), SubDevice.Root,
            new CurveModule(2, new RDMCurveDescription(1, "Linear"), new RDMCurveDescription(2, "Square")), frequency, lockModule, new DisplayLevelModule(51),
            new DMXFailModeModule(new RDMDMX_xxxx_Mode(3, 0, 0, 255)), new DMXStartupModeModule(new RDMDMX_xxxx_Mode(0, 0, 0, 255)));
        await Wait.UntilAsync(() => device.IsInitialized);
        T of<T>() => device.Modules.OfType<T>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(of<ICurveModule>().CurrentText, Is.EqualTo("Square"));
            Assert.That(of<IDisplayLevelModule>().DisplayLevelPercent, Is.EqualTo(20));
            Assert.That(of<IDMXFailModeModule>().FailMode, Is.EqualTo("Scene 3"));
            Assert.That(of<IDMXStartupModeModule>().StartupMode, Is.EqualTo("Off"));
            Assert.That(of<ILockModule>().IsLocked, Is.False);
            lockModule.LockState = 1;
            Assert.That(of<ILockModule>().IsLocked, Is.True);
            // the frequency of the description, without one the frequency in its text
            Assert.That(of<IModulationFrequencyModule>().Frequency, Is.EqualTo(1200));
            frequency.CurrentId = 2;
            Assert.That(of<IModulationFrequencyModule>().Frequency, Is.EqualTo(15000));
            frequency.CurrentId = 3;
            Assert.That(of<IModulationFrequencyModule>().Frequency, Is.Null);
        }
    }

    private sealed class ChoiceExtension : RDMSharp.Extensions.ModulesExtension.AbstractModulesExtension
    {
        public override string Key => "TestChoiceExtension";
        public override EManufacturer Manufacturer => (EManufacturer)0x7C71;
        public override bool TryGetModules(ERDM_Parameter[] parameters, ushort deviceModelId, uint softwareVersionId, out IReadOnlyCollection<Type> modules)
        {
            modules = Array.Empty<Type>();
            return true;
        }
    }
    public sealed class ChoiceWithTexts(AbstractRemoteRDMDevice device) : AbstractChoiceModule(device, "WithTexts", ERDM_Parameter.POWER_STATE)
    {
        public override string DisplayName => Name;
    }
    public sealed class ChoiceWithoutTexts(AbstractRemoteRDMDevice device) : AbstractChoiceModule(device, "WithoutTexts", ERDM_Parameter.DMX_START_ADDRESS)
    {
        public override string DisplayName => Name;
    }

    /// <summary>The define gives the texts of a choice: without any there is nothing to choose, no module is made.</summary>
    [Test]
    public async Task TestChoiceWithoutTextsIsNotMade()
    {
        await MetadataFactory.AwaitInitialize();
        var uid = new UID(0x7C71, 1);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root);
        using var remote = new RDMSharpTests.Devices.Mock.MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var extension = new ChoiceExtension();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(extension.TryCreateModuleInstance(typeof(ChoiceWithTexts), remote, out var made), Is.True);
            Assert.That((made as AbstractChoiceModule)?.IdDescriptionPair, Is.Not.Empty);
            Assert.That(extension.TryCreateModuleInstance(typeof(ChoiceWithoutTexts), remote, out var none), Is.False);
            Assert.That(none, Is.Null);
            (made as IDisposable)?.Dispose();
        }
    }

    [Test]
    public void TestOnlyTheGroupedModulesHaveAGroup()
    {
        Assert.That(ModuleGroup.Of(typeof(DeviceLabelModule)), Is.Null);
        Assert.That(ModuleGroup.Of((IModule)null!), Is.Null);
    }
}
