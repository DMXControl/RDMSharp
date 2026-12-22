using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace RDMSharp.Metadata;

public static partial class MetadataFactory
{
    /// <summary>
    /// The standard parameters (below 0x8000) a manufacturer implemented differently for some of its models: a define with the
    /// manufacturer, the parameter of the standard and a device model (e.g. a parameter a model answers without its request data).
    /// Key: parameter, manufacturer, device model (null: every model of the manufacturer).
    /// </summary>
    private static readonly ConcurrentDictionary<(ERDM_Parameter Parameter, ushort ManufacturerID, ushort? DeviceModelID), byte> modelDefinesOfStandardParameters
        = new ConcurrentDictionary<(ERDM_Parameter, ushort, ushort?), byte>();

    /// <summary>Remembers the define if it replaces a standard parameter for a manufacturer or one of its models.</summary>
    private static void registerModelDefineOfStandardParameter(MetadataJSONObjectDefine define)
    {
        if (define is null || define.PID >= 0x8000 || define.ManufacturerID == 0 || (ERDM_Parameter)define.PID == ERDM_Parameter.QUEUED_MESSAGE)
            return;
        modelDefinesOfStandardParameters.TryAdd(((ERDM_Parameter)define.PID, define.ManufacturerID, define.DeviceModelID), 0);
    }

    /// <summary>
    /// Whether the manufacturer brings its own define of the standard <paramref name="parameter"/> for <paramref name="deviceModelID"/>
    /// (or for all its models): the parameter is then described by that define for these devices, not by the one of the standard.
    /// Known once the defines are loaded (<see cref="AwaitInitialize"/>).
    /// </summary>
    public static bool HasModelDefineOfStandardParameter(ERDM_Parameter parameter, ushort manufacturerID, ushort? deviceModelID)
    {
        if (manufacturerID == 0 || modelDefinesOfStandardParameters.IsEmpty)
            return false;
        return modelDefinesOfStandardParameters.ContainsKey((parameter, manufacturerID, null))
            || (deviceModelID is ushort model && modelDefinesOfStandardParameters.ContainsKey((parameter, manufacturerID, model)));
    }

    /// <summary>The defines of standard parameters for a manufacturer or a model that were added in code (<see cref="AddModelDefineOfStandardParameter"/>).</summary>
    private static readonly List<MetadataJSONObjectDefine> addedModelDefines = new List<MetadataJSONObjectDefine>();

    /// <summary>
    /// Adds a manufacturer's own define of a standard parameter (below 0x8000) for one of its models (<see cref="MetadataJSONObjectDefine.DeviceModelID"/>,
    /// optional a software version) or for all its models, for a model that implemented the parameter differently than the standard.
    /// A JSON define of this kind in the defines of an extension is taken the same way. Add it before the devices are read.
    /// </summary>
    public static void AddModelDefineOfStandardParameter(MetadataJSONObjectDefine define)
    {
        ArgumentNullException.ThrowIfNull(define);
        if (define.PID >= 0x8000 || define.ManufacturerID == 0)
            throw new ArgumentException("Only a define of a standard parameter (below 0x8000) for a manufacturer", nameof(define));
        lock (addedModelDefines)
            addedModelDefines.Add(define);
        registerModelDefineOfStandardParameter(define);
        // a define picked before for a device of this manufacturer is picked again
        foreach (var bag in parameterBagDefineCache.Keys)
            if (bag.PID == (ERDM_Parameter)define.PID && bag.ManufacturerID == define.ManufacturerID)
                parameterBagDefineCache.TryRemove(bag, out _);
    }

    /// <summary>The defines added in code for <paramref name="parameter"/> of <paramref name="manufacturerID"/>.</summary>
    private static List<MetadataJSONObjectDefine> addedModelDefinesOf(ushort pid, ushort manufacturerID)
    {
        lock (addedModelDefines)
            return addedModelDefines.FindAll(d => d.PID == pid && d.ManufacturerID == manufacturerID);
    }

    /// <summary>The standard parameters with a define of their own for the manufacturer or one of its models.</summary>
    public static IReadOnlyCollection<(ERDM_Parameter Parameter, ushort ManufacturerID, ushort? DeviceModelID)> ModelDefinesOfStandardParameters
        => new List<(ERDM_Parameter, ushort, ushort?)>(modelDefinesOfStandardParameters.Keys).AsReadOnly();
}
