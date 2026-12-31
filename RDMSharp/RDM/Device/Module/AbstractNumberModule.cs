using System;
using System.Globalization;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The base of the modules manufacturers have for one number (GET and SET). The module implements the interface of its meaning
/// (e.g. <see cref="IDisplayLevelModule"/>) and gives the number as this wants it.
/// </summary>
public abstract class AbstractNumberModule<T> : AbstractSimpleNumericParameterIDModule<T>, INumberModule
    where T : struct, IComparable, IConvertible, IFormattable
{
    public uint? Number => Value is T value ? Convert.ToUInt32(value, CultureInfo.InvariantCulture) : null;
    public uint MinNumber { get; }
    public uint MaxNumber { get; }

    protected AbstractNumberModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter parameter, T minimum, T maximum)
        : base(remoteDevice, name, parameter, ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
        MinNumber = Convert.ToUInt32(minimum, CultureInfo.InvariantCulture);
        MaxNumber = Convert.ToUInt32(maximum, CultureInfo.InvariantCulture);
    }

    public Task<bool> SetNumberAsync(uint number)
        => number < MinNumber || number > MaxNumber ? Task.FromResult(false) : SetValue((T)Convert.ChangeType(number, typeof(T), CultureInfo.InvariantCulture));

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Value))
            OnPropertyChanged(nameof(Number));
    }
}
