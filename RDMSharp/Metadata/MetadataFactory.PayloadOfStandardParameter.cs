using System;
using System.Collections.Concurrent;
using System.Linq;

namespace RDMSharp.Metadata;

public static partial class MetadataFactory
{
    private static readonly ConcurrentDictionary<(ushort ManufacturerID, ERDM_Parameter Parameter), ERDM_Parameter> payloadOfStandardParameter = new();

    /// <summary>
    /// A manufacturer specific <paramref name="parameter"/> of <paramref name="manufacturer"/> whose Parameter Data is that of the
    /// <paramref name="standardParameter"/> (e.g. a parameter of a draft of a standard, used by devices of the manufacturer before the
    /// standard took its own parameter): without a define of its own it gets the define and the payload objects of the standard parameter.
    /// A define of the manufacturer for <paramref name="parameter"/> wins.
    /// </summary>
    public static void RegisterPayloadOfStandardParameter(EManufacturer manufacturer, ERDM_Parameter parameter, ERDM_Parameter standardParameter)
    {
        if (manufacturer == EManufacturer.ESTA)
            throw new ArgumentException("A manufacturer", nameof(manufacturer));
        if ((ushort)parameter < 0x8000)
            throw new ArgumentOutOfRangeException(nameof(parameter), "A manufacturer specific parameter (0x8000-0xFFDF)");
        if ((ushort)standardParameter >= 0x8000)
            throw new ArgumentOutOfRangeException(nameof(standardParameter), "A parameter of the standard (below 0x8000)");
        payloadOfStandardParameter[((ushort)manufacturer, parameter)] = standardParameter;
        // a define looked up before (none) is looked up again
        foreach (var bag in parameterBagDefineCache.Keys.Where(b => b.PID == parameter && b.ManufacturerID == (ushort)manufacturer).ToArray())
            parameterBagDefineCache.TryRemove(bag, out _);
    }

    /// <summary>The standard parameter whose Parameter Data <paramref name="parameter"/> of <paramref name="manufacturerID"/> has (see <see cref="RegisterPayloadOfStandardParameter"/>), else <paramref name="parameter"/>.</summary>
    public static ERDM_Parameter PayloadParameterOf(ushort manufacturerID, ERDM_Parameter parameter)
        => manufacturerID != 0 && payloadOfStandardParameter.TryGetValue((manufacturerID, parameter), out var standard) ? standard : parameter;
}
