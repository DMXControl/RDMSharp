using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Concurrent;
using System.Linq;

namespace RDMSharp.Metadata;

public static partial class MetadataFactory
{
    private static readonly ConcurrentDictionary<(ushort ManufacturerID, ERDM_Parameter Parameter), byte[]> notApplicablePayloads = new();

    /// <summary>
    /// The devices of <paramref name="manufacturer"/> answer a GET of the manufacturer specific <paramref name="parameter"/> with
    /// <paramref name="parameterData"/> when it does not apply at present (e.g. a setting of a wireless link without that link), although
    /// a value of the parameter is longer. Such an answer is no fault: it gives no value and is not reported as an anomaly.
    /// Parameter Data that fits the define is always taken as a value.
    /// </summary>
    public static void RegisterNotApplicablePayload(EManufacturer manufacturer, ERDM_Parameter parameter, params byte[] parameterData)
    {
        if (manufacturer == EManufacturer.ESTA)
            throw new ArgumentException("A manufacturer", nameof(manufacturer));
        if ((ushort)parameter < 0x8000)
            throw new ArgumentOutOfRangeException(nameof(parameter), "A manufacturer specific parameter (0x8000-0xFFDF)");
        ArgumentNullException.ThrowIfNull(parameterData);
        notApplicablePayloads[((ushort)manufacturer, parameter)] = parameterData.ToArray();
    }

    /// <summary>Whether <paramref name="data"/> is the registered "not applicable" of <paramref name="parameter"/> (<see cref="RegisterNotApplicablePayload"/>).</summary>
    public static bool IsNotApplicable(ParameterBag parameter, Command.ECommandDublicate commandType, byte[] data)
        => commandType == Command.ECommandDublicate.GetResponse && data is not null
            && notApplicablePayloads.TryGetValue((parameter.ManufacturerID, parameter.PID), out var registered) && registered.AsSpan().SequenceEqual(data);
}
