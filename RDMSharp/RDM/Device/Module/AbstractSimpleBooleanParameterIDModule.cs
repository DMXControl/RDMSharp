using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public abstract class AbstractSimpleBooleanParameterIDModule : AbstractSimpleParameterIDModule
{
    public override object CurrentValue => Value;
    private bool initialized = false;
    private bool _value;
    protected bool? Value
    {
        get
        {
            if (ParentDevice is null)
                return _value;
            if (ParentDevice.TryGetParameterValue(ModuleParameter, out object res) && tryConvert(res, out bool typed))
                return typed;
            // not known: the remote device did not tell it (yet), or it answered that it is not applicable
            return ParentRemoteDevice is null ? _value : null;
        }
        set
        {
            if (value is null)
                return;

            if (ParentRemoteDevice is not null)
            {
                // the remote device decides: the value changes when it acknowledged the SET and its answer is in the cache
                if (ParentRemoteDevice.TryGetParameterValue(ModuleParameter, out object current) && tryConvert(current, out bool known) && bool.Equals(known, value.Value))
                    return;
                bool requested = value.Value;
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
            if (initialized && bool.Equals(Value, value.Value))
                return;

            _value = value.Value;
            initialized = true;
            ParentGeneratedDevice?.setParameterValue(ModuleParameter, value.Value);
        }
    }

    private static bool tryConvert(object stored, out bool value)
    {
        if (stored is bool b)
        {
            value = b;
            return true;
        }
        value = default;
        return false;
    }

    private readonly bool _initialValue;
    public AbstractSimpleBooleanParameterIDModule(
        bool initialValue,
        string name,
        ERDM_Parameter supportedParameter,
        ERDM_CommandClass supportedCommandClass) : base(
            name,
            supportedParameter,
            supportedCommandClass)
    {
        _initialValue = initialValue;
    }
    public AbstractSimpleBooleanParameterIDModule(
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

    protected async Task<bool> SetValue(bool value)
    {
        return await ParentRemoteDevice.SetParameter(ModuleParameter, value);
    }
}
