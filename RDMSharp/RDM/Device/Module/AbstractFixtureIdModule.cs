using System;
using System.Globalization;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A fixture ID in a parameter (one number, GET and SET). The parameters of the manufacturers all have the same name, so a controller
/// shows them together (<see cref="IFixtureIdModule"/>); DEVICE_UNIT_NUMBER keeps its own name and is the fallback.
/// </summary>
public abstract class AbstractFixtureIdModule<T> : AbstractSimpleNumericParameterIDModule<T>, IFixtureIdModule
    where T : struct, IComparable, IConvertible, IFormattable
{
    public const string ModuleName = "FixtureID";
    public const string ModuleDisplayName = "Fixture ID";

    public override string DisplayName => ModuleDisplayName;

    public uint? FixtureId => Value is T value ? Convert.ToUInt32(value, CultureInfo.InvariantCulture) : null;
    public uint MinFixtureId { get; }
    public uint MaxFixtureId { get; }
    public uint? UnassignedFixtureId { get; }
    public virtual bool IsFallback => false;

    protected AbstractFixtureIdModule(T fixtureId, ERDM_Parameter parameter, T minimum, T maximum, T? unassigned = null)
        : this(fixtureId, ModuleName, parameter, minimum, maximum, unassigned)
    {
    }
    protected AbstractFixtureIdModule(AbstractRemoteRDMDevice remoteDevice, ERDM_Parameter parameter, T minimum, T maximum, T? unassigned = null)
        : this(remoteDevice, ModuleName, parameter, minimum, maximum, unassigned)
    {
    }

    /// <summary>A fixture ID under a name of its own (e.g. DEVICE_UNIT_NUMBER).</summary>
    protected AbstractFixtureIdModule(T fixtureId, string name, ERDM_Parameter parameter, T minimum, T maximum, T? unassigned = null) : base(
        fixtureId,
        name,
        parameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
        (MinFixtureId, MaxFixtureId, UnassignedFixtureId) = limits(minimum, maximum, unassigned);
    }
    protected AbstractFixtureIdModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter parameter, T minimum, T maximum, T? unassigned = null) : base(
        remoteDevice,
        name,
        parameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
        (MinFixtureId, MaxFixtureId, UnassignedFixtureId) = limits(minimum, maximum, unassigned);
    }

    private static (uint, uint, uint?) limits(T minimum, T maximum, T? unassigned)
        => (Convert.ToUInt32(minimum, CultureInfo.InvariantCulture), Convert.ToUInt32(maximum, CultureInfo.InvariantCulture),
            unassigned is T u ? Convert.ToUInt32(u, CultureInfo.InvariantCulture) : null);

    public async Task<bool> SetFixtureId(uint fixtureId)
    {
        if (fixtureId < MinFixtureId || fixtureId > MaxFixtureId)
            return false;
        T value = (T)Convert.ChangeType(fixtureId, typeof(T), CultureInfo.InvariantCulture);
        if (ParentRemoteDevice is null)
        {
            Value = value;
            return true;
        }
        return await SetValue(value);
    }

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (string.Equals(nameof(Value), propertyName))
            OnPropertyChanged(nameof(FixtureId));
    }
}
