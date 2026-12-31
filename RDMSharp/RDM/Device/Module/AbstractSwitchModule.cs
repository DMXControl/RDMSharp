using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The base of the modules manufacturers have for a switch in a parameter of their own (one boolean, GET and SET). The module implements
/// the interface of its meaning (e.g. <see cref="ILockModule"/>).
/// </summary>
public abstract class AbstractSwitchModule : AbstractSimpleBooleanParameterIDModule
{
    /// <summary><c>null</c> until it is known.</summary>
    public bool? IsOn => Value;
    public string OnText { get; }
    public string OffText { get; }

    protected AbstractSwitchModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter parameter, string onText = "On", string offText = "Off")
        : base(remoteDevice, name, parameter, ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
        OnText = onText;
        OffText = offText;
    }

    /// <summary>Switches the device; <c>true</c> when the device accepted it.</summary>
    public Task<bool> SetValueAsync(bool on) => SetValue(on);

    public override string ValueText => IsOn switch { true => OnText, false => OffText, _ => null };

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Value))
            OnPropertyChanged(nameof(IsOn));
    }
}
