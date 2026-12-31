using System;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public abstract class AbstractSimpleNumericParameterIDModule<T> : AbstractSimpleParameterIDModule where T : struct, IComparable, IConvertible, IFormattable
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

    private bool tryConvert(object stored, out T value) => TryConvertStoredValue(stored, out value);

    /// <summary>
    /// The value the device stores as <typeparamref name="T"/>. The device can store another number type (e.g. a scaled value of a define
    /// with a prefix), it is converted if it fits.
    /// </summary>
    protected virtual bool TryConvertStoredValue(object stored, out T value)
    {
        if (stored is T typed)
        {
            value = typed;
            return true;
        }
        if (stored is IConvertible convertible)
        {
            try
            {
                value = (T)Convert.ChangeType(convertible, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception e) when (e is OverflowException or InvalidCastException or FormatException)
            {
            }
        }
        value = default;
        return false;
    }

    private readonly T _initialValue;
    public AbstractSimpleNumericParameterIDModule(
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
    public AbstractSimpleNumericParameterIDModule(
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
