using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using RDMSharp.Metadata.JSON.OneOfTypes;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module.Generic;

/// <summary>
/// A SET only parameter without request data, built from its define: an action (e.g. "Recalibrate Fixture", "Wireless Link").
/// It has no value, <see cref="PerformAsync"/> sends the SET. Also a SET only parameter whose one number can have only one value
/// (e.g. "Wireless Unlink": 1 = "Perform Unlink"): the SET sends that value (<see cref="Value"/>).
/// Unlike the other generic modules it is also created for manufacturer internal parameters (e.g. SGM "Internal Test Pixel"),
/// an application shows those apart (<see cref="IsManufacturerInternal"/>).
/// </summary>
public sealed class GenericActionModule : AbstractParameterIDModule, IGenericModule
{
    public override string DisplayName { get; }
    public ERDM_Parameter Parameter { get; }
    public MetadataJSONObjectDefine Define { get; }
    public ERDM_CommandClass SupportedCommandClass => ERDM_CommandClass.SET;
    /// <summary>A parameter the manufacturer marks as internal (service, test, ...).</summary>
    public bool IsManufacturerInternal { get; }
    /// <summary>The one value the SET sends; <c>null</c> for a SET without data.</summary>
    public object Value { get; }
    /// <summary>The name of <see cref="Value"/> in the define (e.g. "Perform Unlink"), if it has one.</summary>
    public string ValueName { get; }

    internal GenericActionModule(AbstractRemoteRDMDevice remoteDevice, MetadataJSONObjectDefine define, ERDM_Parameter parameter, bool isManufacturerInternal)
        : base(remoteDevice, GenericModuleFactory.ModuleName(define, parameter), parameter)
    {
        Define = define;
        Parameter = parameter;
        DisplayName = GenericModuleFactory.DisplayNameOf(define);
        IsManufacturerInternal = isManufacturerInternal;
        TryGetAction(define, out object value, out string valueName);
        Value = value;
        ValueName = valueName;
    }

    /// <summary>Sends the SET (without data).</summary>
    public Task<bool> PerformAsync() => ParentRemoteDevice is null ? Task.FromResult(false) : ParentRemoteDevice.SetParameter(Parameter, Value);

    /// <summary>The define is a SET without GET, without request data or with one number that can have only one value: an action.</summary>
    internal static bool IsAction(MetadataJSONObjectDefine define) => TryGetAction(define, out _, out _);

    private static bool TryGetAction(MetadataJSONObjectDefine define, out object value, out string valueName)
    {
        value = null;
        valueName = null;
        if (define is null || define.GetRequest.HasValue || !define.SetRequest.HasValue)
            return false;
        if (define.SetRequest.Value.GetIsEmpty())
            return true;
        define.GetCommand(Command.ECommandDublicate.SetRequest, out Command? command);
        if (command is not Command cmd)
            return false;
        OneOfTypes field;
        if (cmd.SingleField is OneOfTypes single)
            field = single;
        else if (cmd.ListOfFields is { Length: 1 } list)
            field = list[0];
        else
            return false;
        (object Value, string Name)? fixedValue = field switch
        {
            { IntegerType_UInt8: { } t } => only(t),
            { IntegerType_Int8: { } t } => only(t),
            { IntegerType_UInt16: { } t } => only(t),
            { IntegerType_Int16: { } t } => only(t),
            { IntegerType_UInt32: { } t } => only(t),
            { IntegerType_Int32: { } t } => only(t),
            _ => null
        };
        if (fixedValue is not { } found)
            return false;
        value = found.Value;
        valueName = found.Name;
        return true;

        // the one value: the only label the value is restricted to, or ranges that all allow just the same value
        static (object, string)? only<T>(IntegerType<T> type) where T : struct, IComparable, IConvertible, IFormattable
        {
            long? candidate = null;
            if (type.RestrictToLabeled == true && type.Labels is { Length: 1 } labels)
                candidate = labels[0].Value;
            else if (type.Ranges is { Length: > 0 } ranges && ranges.All(r => r.Minimum.Equals(r.Maximum) && r.Minimum.Equals(ranges[0].Minimum)))
                candidate = Convert.ToInt64(ranges[0].Minimum);
            if (candidate is not long number)
                return null;
            T typed;
            try
            {
                typed = (T)Convert.ChangeType(number, typeof(T));
            }
            catch (OverflowException)
            {
                return null;
            }
            if (type.Ranges is { Length: > 0 } allowed && !allowed.Any(r => r.IsInRange(typed)))
                return null;
            return (typed, type.Labels?.FirstOrDefault(l => l.Value == number)?.DisplayName ?? type.Labels?.FirstOrDefault(l => l.Value == number)?.Name);
        }
    }
}
