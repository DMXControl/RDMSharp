using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public abstract class AbstractSimpleStringParameterIDModule : AbstractSimpleParameterIDModule
{
    public override object CurrentValue => Value;
    private bool initialized = false;
    private string _value;
    protected string Value
    {
        get
        {
            if (ParentDevice is null)
                return _value;
            if (ParentDevice.TryGetParameterValue(ModuleParameter, out object res) && tryConvert(res, out string typed))
                return typed;
            return _value;
        }
        set
        {
            if (value is null)
                return;

            if (ParentRemoteDevice is not null)
            {
                // the remote device decides: the value changes when it acknowledged the SET and its answer is in the cache
                if (ParentRemoteDevice.TryGetParameterValue(ModuleParameter, out object current) && tryConvert(current, out string known) && string.Equals(known, value))
                    return;
                string requested = value;
                RunSafe(async () =>
                {
                    bool success = false;
                    try
                    {
                        success = await SetValue(requested);
                    }
                    finally
                    {
                        // a binding that already shows the requested value goes back to the value of the device
                        if (!success)
                            OnPropertyChanged(nameof(Value));
                    }
                });
                return;
            }

            // compare with the stored value of the device, the field is outdated after a SET by RDM
            if (initialized && string.Equals(Value, value))
                return;

            _value = value;
            initialized = true;
            ParentGeneratedDevice?.setParameterValue(ModuleParameter, value);
        }
    }

    private static bool tryConvert(object stored, out string value)
    {
        value = stored as string;
        return value is not null;
    }

    private readonly string _initialValue;
    public AbstractSimpleStringParameterIDModule(
        string initialValue,
        string name,
        ERDM_Parameter supportedParameter,
        ERDM_CommandClass supportedCommandClass) : base(
            name,
            supportedParameter,
            supportedCommandClass)
    {
        _initialValue = initialValue;
    }
    public AbstractSimpleStringParameterIDModule(
        AbstractRemoteRDMDevice remoteDevice,
        string name,
        ERDM_Parameter supportedParameter,
        ERDM_CommandClass supportedCommandClass) : base(
            remoteDevice,
            name,
            supportedParameter,
            supportedCommandClass)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        this.Value = _initialValue;
    }

    /// <summary>The value the module was built with, set again by SET FACTORY_DEFAULTS (generated device only).</summary>
    protected internal override void RestoreFactoryDefault()
    {
        if (ParentGeneratedDevice is null || !IsFactoryDefaultSetting)
            return;
        this.Value = _initialValue;
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ModuleParameter)
            OnPropertyChanged(nameof(Value));
    }

    protected async Task<bool> SetValue(string value)
    {
        return await ParentRemoteDevice.SetParameter(ModuleParameter, value);
    }
}
