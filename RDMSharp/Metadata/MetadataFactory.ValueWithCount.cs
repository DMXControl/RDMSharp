using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Concurrent;

namespace RDMSharp.Metadata;

public static partial class MetadataFactory
{
    private static readonly ConcurrentDictionary<(ushort ManufacturerID, ERDM_Parameter Parameter), byte> valuesWithCount = new();

    /// <summary>
    /// The devices of <paramref name="manufacturer"/> answer a GET of the manufacturer specific <paramref name="parameter"/> with the
    /// value and the number of values (as CURVE or DMX_PERSONALITY of the standard do), a SET has the value only. The define describes the
    /// value alone, so that it can be chosen like every other single value: the number behind it is left out.
    /// </summary>
    public static void RegisterValueWithCount(EManufacturer manufacturer, ERDM_Parameter parameter)
    {
        if (manufacturer == EManufacturer.ESTA)
            throw new ArgumentException("A manufacturer", nameof(manufacturer));
        if ((ushort)parameter < 0x8000)
            throw new ArgumentOutOfRangeException(nameof(parameter), "A manufacturer specific parameter (0x8000-0xFFDF)");
        valuesWithCount[((ushort)manufacturer, parameter)] = 0;
    }

    /// <summary>
    /// The value of <paramref name="data"/> without the number of values behind it, if <paramref name="parameter"/> is registered
    /// (<see cref="RegisterValueWithCount"/>) and answered this way; else <paramref name="data"/> as it is.
    /// </summary>
    public static byte[] WithoutCount(ParameterBag parameter, Command.ECommandDublicate commandType, byte[] data)
        => commandType == Command.ECommandDublicate.GetResponse && data?.Length == 2 && valuesWithCount.ContainsKey((parameter.ManufacturerID, parameter.PID))
            ? new[] { data[0] }
            : data;
}
