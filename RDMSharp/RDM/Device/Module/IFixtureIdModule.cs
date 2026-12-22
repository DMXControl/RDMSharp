using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The number that identifies a fixture in the rig (its fixture ID), whatever parameter the device keeps it in: a parameter of the
/// manufacturer (e.g. "Fixture ID") or DEVICE_UNIT_NUMBER of E1.37-5. A controller shows all of them in one place.
/// </summary>
public interface IFixtureIdModule : IModule
{
    /// <summary>The fixture ID, null while it was not read.</summary>
    uint? FixtureId { get; }
    uint MinFixtureId { get; }
    uint MaxFixtureId { get; }
    /// <summary>The value that means "no fixture ID", null if every value is a fixture ID.</summary>
    uint? UnassignedFixtureId { get; }
    /// <summary>
    /// A parameter that is used as the fixture ID only if the device has no parameter for it of its own (DEVICE_UNIT_NUMBER):
    /// a parameter of the manufacturer comes first.
    /// </summary>
    bool IsFallback { get; }

    /// <summary>Sets the fixture ID, false if the device did not take it (or it is out of range).</summary>
    Task<bool> SetFixtureId(uint fixtureId);
}
