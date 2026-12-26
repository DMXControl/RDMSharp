using Json.Schema;
using Microsoft.Extensions.Logging;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace RDMSharp.Metadata;

public static partial class MetadataFactory
{
    /// <summary>The defines added while the program runs (<see cref="TryAddOwnDefine"/>), by their key.</summary>
    private static readonly ConcurrentDictionary<string, MetadataJSONObjectDefine> ownDefines = new ConcurrentDictionary<string, MetadataJSONObjectDefine>();

    /// <summary>
    /// Adds a define of one's own while the program runs (e.g. to try the layout of a parameter). It is checked against the JSON schema
    /// of the defines and comes before the built-in ones: for its manufacturer and PID, and if it names them, only for its device model
    /// and software version. A define with the same manufacturer, PID, model and software version is replaced.
    /// </summary>
    /// <param name="json">The define as JSON.</param>
    /// <param name="key">The key to remove it again (<see cref="RemoveOwnDefine"/>), otherwise null.</param>
    /// <param name="reason">Why it was not taken, otherwise null.</param>
    public static bool TryAddOwnDefine(string json, out string key, out string reason)
    {
        key = null;
        reason = null;
        try
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                reason = "The JSON is empty";
                return false;
            }
            var schemaVersion = waitForSchemaVersion();
            using JsonDocument document = JsonDocument.Parse(json);
            EvaluationResults result = getRuntimeJsonSchema(schemaVersion).Evaluate(document.RootElement, options);
            if (!result.IsValid)
            {
                var errors = result.Details
                    .Where(x => !x.IsValid)
                    .SelectMany(x => x.Errors?.Select(error => $"{x.InstanceLocation}: {error.Value}") ?? Enumerable.Empty<string>());
                reason = $"The JSON does not fit the schema: {string.Join("; ", errors)}";
                return false;
            }

            MetadataJSONObjectDefine define = JsonSerializer.Deserialize<MetadataJSONObjectDefine>(json);
            key = ownDefineKey(define);
            ownDefines[key] = define;
            forgetCachedDefines(define.PID);
            Logger?.LogInformation($"Own define {key} added");
            return true;
        }
        catch (Exception ex)
        {
            key = null;
            reason = $"{ex.GetType().Name}: {ex.Message}";
            return false;
        }
    }

    /// <summary>Removes a define added by <see cref="TryAddOwnDefine"/>; the built-in define (if there is one) counts again.</summary>
    /// <returns>false if there is no own define with this key.</returns>
    public static bool RemoveOwnDefine(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !ownDefines.TryRemove(key, out var define))
            return false;
        forgetCachedDefines(define.PID);
        Logger?.LogInformation($"Own define {key} removed");
        return true;
    }

    /// <summary>Manufacturer, PID, device model and software version ("*" for all), e.g. "0x1234:0x8001:0x0005:*".</summary>
    private static string ownDefineKey(MetadataJSONObjectDefine define)
        => string.Join(":",
            $"0x{define.ManufacturerID:X4}",
            $"0x{define.PID:X4}",
            define.DeviceModelID is ushort model ? $"0x{model:X4}" : "*",
            define.SoftwareVersionID is uint software ? software.ToString(CultureInfo.InvariantCulture) : "*");

    /// <summary>The defines found before for <paramref name="pid"/> are looked for again (an own define came or went).</summary>
    private static void forgetCachedDefines(ushort pid)
    {
        foreach (var bag in parameterBagDefineCache.Keys.Where(b => (ushort)b.PID == pid).ToArray())
            parameterBagDefineCache.TryRemove(bag, out _);
    }

    /// <summary>
    /// The own define that fits <paramref name="parameter"/> best: for its software version, else for its model, else for all models;
    /// null if there is none.
    /// </summary>
    private static MetadataJSONObjectDefine ownDefineOf(ParameterBag parameter)
    {
        if (ownDefines.IsEmpty)
            return null;
        List<MetadataJSONObjectDefine> fitting = ownDefines.Values
            .Where(d => d.PID == (ushort)parameter.PID && d.ManufacturerID == parameter.ManufacturerID)
            .Where(d => d.DeviceModelID is null || d.DeviceModelID == parameter.DeviceModelID)
            .Where(d => d.SoftwareVersionID is null || d.SoftwareVersionID == parameter.SoftwareVersionID)
            .ToList();
        return fitting
            .OrderByDescending(d => d.SoftwareVersionID is not null)
            .ThenByDescending(d => d.DeviceModelID is not null)
            .ThenByDescending(d => d.Version)
            .FirstOrDefault();
    }
}
