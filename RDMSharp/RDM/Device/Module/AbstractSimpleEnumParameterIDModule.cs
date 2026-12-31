using System;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public abstract class AbstractSimpleEnumParameterIDModule<T> : AbstractSimpleParameterIDModule where T : struct, Enum
{
    public override object CurrentValue => Value;
    private bool initialized = false;
    private T _value;
    protected T? Value
    {
        get
        {
            if (ParentDevice is null)
                return _value;
            if (ParentDevice.TryGetParameterValue(ModuleParameter, out object res) && tryConvert(res, out T typed))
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
                if (ParentRemoteDevice.TryGetParameterValue(ModuleParameter, out object current) && tryConvert(current, out T known) && Object.Equals(known, value.Value))
                    return;
                T requested = value.Value;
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
            if (initialized && Object.Equals(Value, value.Value))
                return;

            _value = value.Value;
            initialized = true;
            ParentGeneratedDevice?.setParameterValue(ModuleParameter, value.Value);
        }
    }

    /// <summary>The stored value as the enum; a device cache can also hold the raw number of the enum.</summary>
    private static bool tryConvert(object stored, out T value)
    {
        switch (stored)
        {
            case T typed:
                value = typed;
                return true;
            case byte or sbyte or short or ushort or int or uint or long or ulong:
                value = (T)Enum.ToObject(typeof(T), stored);
                return true;
        }
        value = default;
        return false;
    }

    private readonly T _initialValue;
    public AbstractSimpleEnumParameterIDModule(
        T initialValue,
        string name,
        ERDM_Parameter supportedParameter,
        ERDM_CommandClass supportedCommandClass) : base(
            name,
            supportedParameter,
            supportedCommandClass)
    {
        _initialValue = initialValue;
    }
    public AbstractSimpleEnumParameterIDModule(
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

    protected async Task<bool> SetValue(T value)
    {
        return await ParentRemoteDevice.SetParameter(ModuleParameter, value);
    }
}
