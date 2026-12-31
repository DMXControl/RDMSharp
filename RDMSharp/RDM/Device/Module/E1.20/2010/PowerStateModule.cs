using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class PowerStateModule : AbstractSimpleEnumParameterIDModule<ERDM_PowerState>
{
    private const string _moduleName = "PowerState";
    private const string _moduleDisplayName = "Power State";
    private static readonly ERDM_Parameter _moduleParameter = ERDM_Parameter.POWER_STATE;

    public sealed override string DisplayName => _moduleDisplayName;

    public ERDM_PowerState? PowerState
    {
        get
        {
            return base.Value;
        }
        set
        {
            base.Value = value;
        }
    }

    /// <summary>
    /// Whether the power state can be set: <c>false</c> once the remote device refused a SET with UNSUPPORTED_COMMAND_CLASS or said that it
    /// only supports GET.
    /// </summary>
    public bool IsSettable
        => ParentRemoteDevice?.DeviceModel?.GetSupportedParameters()?.FirstOrDefault(p => p.Parameter == _moduleParameter)?.UnsupportedCommandClasses.HasFlag(ERDM_CommandClass.SET) != true;

    public PowerStateModule(ERDM_PowerState initialPowerState) : base(
        initialPowerState,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }
    public PowerStateModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (string.Equals(nameof(Value), propertyName))
            OnPropertyChanged(nameof(PowerState));
    }


    public async Task<bool> SetPowerState(ERDM_PowerState powerState)
    {
        bool settable = IsSettable;
        try
        {
            return await base.SetValue(powerState);
        }
        finally
        {
            if (settable != IsSettable)
                OnPropertyChanged(nameof(IsSettable));
        }
    }
}