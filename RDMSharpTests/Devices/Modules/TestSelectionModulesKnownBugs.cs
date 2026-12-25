using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// Behaviour of CURVE, OUTPUT_RESPONSE_TIME and MODULATION_FREQUENCY the modules once did not have.
/// </summary>
public abstract class SelectionModuleKnownBugs<TModule, TAdapter> : SelectionModuleFixtureBase<TModule, TAdapter>
    where TModule : AbstractParameterIDModule
    where TAdapter : SelectionModuleAdapter<TModule>, new()
{
    /// <summary>
    /// A controller that reads a setting the device reports (e.g. changed at the device itself) must not write it back:
    /// a SET is a change requested by the user, not the echo of a GET.
    /// </summary>
    [Test, MaxTime(60000)]
    public async Task TestReadingAChangedSettingSendsNoSet()
    {
        var uid = Uid(0);
        var sets = new ConcurrentQueue<RDMMessage>();
        GlobalTestSetup.DropRequest = m =>
        {
            if (m.DestUID == uid && m.Command == ERDM_Command.SET_COMMAND && m.Parameter == Parameter)
                sets.Enqueue(m);
            return false;
        };
        using var generated = new MockGeneratedDevice1(uid);
        using var remote = new ValueInjectDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = CreateRemote(remote);
        remote.Inject(Parameter, Response(1, 3));
        await Wait.UntilAsync(() => CurrentIdOf(module) == 1);

        remote.Inject(Parameter, Response(3, 3));
        await Wait.UntilAsync(() => !sets.IsEmpty, 1000);
        Assert.That(sets, Is.Empty, "reading a value is no reason to send a SET");
    }

    /// <summary>
    /// The descriptions (CURVE_DESCRIPTION, ...) are read after the setting itself: once they are there, they are shown,
    /// not the numbers that stand in for them.
    /// </summary>
    [Test, MaxTime(60000)]
    public async Task TestDescriptionsReadLaterAreShown()
    {
        var uid = Uid(1);
        using var generated = new MockGeneratedDevice1(uid);
        using var remote = new ValueInjectDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = CreateRemote(remote);
        remote.Inject(Parameter, Response(1, 3));
        await Wait.UntilAsync(() => DescriptionsOf(module).Count == 3);

        foreach (var (id, text) in ENTRIES)
            remote.Inject(DescriptionParameter, Description(id, text), id);
        await Wait.UntilAsync(() => DescriptionsOf(module).TryGetValue(1, out var text) && text == ENTRIES[0].Text, 1000);
        Assert.That(DescriptionsOf(module), Is.EquivalentTo(ENTRIES.ToDictionary(e => e.Id, e => e.Text)));
    }

}

[TestFixture]
public class TestCurveModuleKnownBugs : SelectionModuleKnownBugs<CurveModule, CurveAdapter>
{
    protected override ushort ManufacturerBase => 0x7BF0;
}

[TestFixture]
public class TestOutputResponseTimeModuleKnownBugs : SelectionModuleKnownBugs<OutputResponseTimeModule, OutputResponseTimeAdapter>
{
    protected override ushort ManufacturerBase => 0x7BF2;
}

[TestFixture]
public class TestModulationFrequencyModuleKnownBugs : SelectionModuleKnownBugs<ModulationFrequencyModule, ModulationFrequencyAdapter>
{
    protected override ushort ManufacturerBase => 0x7BF4;
}
