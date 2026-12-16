using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace RDMSharp.RDM.Device;

/// <summary>
/// What a device does with a parameter that is not as the standard (ANSI E1.20 / E1.37) says. RDMSharp copes with it (asks again,
/// repairs, ignores); the anomaly documents it, per device in its <see cref="ParameterMetadata"/> and collected for all devices of a model
/// in the <see cref="RDMDeviceModel"/>.
/// </summary>
public enum EParameterAnomaly
{
    [Description("Answers UNKNOWN_PID although the device lists the parameter (SUPPORTED_PARAMETERS) or the standard requires it.")]
    UnknownPid,

    [Description("A missing index (e.g. a description that does not exist) is answered with another NACK reason than DATA_OUT_OF_RANGE.")]
    WrongNackForMissingIndex,

    [Description("The Parameter Data does not fit the define; its meaning was unambiguous and it was completed.")]
    FaultyPayloadRepaired,

    [Description("The Parameter Data does not fit the define and is ignored.")]
    FaultyPayloadIgnored,

    [Description("No answer at all (no NACK) while the device answers everything else: an unsupported parameter is ignored instead of NACK UNKNOWN_PID.")]
    Silent,

    [Description("QUEUED_MESSAGE reports the same message count again and again: the queue is never emptied.")]
    QueuedMessageCounterStuck,
}

/// <summary>One kind of anomaly of one parameter: how often, since when, which devices, and the last example.</summary>
public sealed class ParameterAnomaly
{
    private readonly object _lock = new();
    private readonly HashSet<UID> _devices = new();

    public ERDM_Parameter Parameter { get; }
    public EParameterAnomaly Kind { get; }

    /// <summary>What is not as the standard says (the general text of the kind).</summary>
    public string Description => descriptionOf(Kind);

    /// <summary>The last concrete case, e.g. "index 4: UNSUPPORTED_COMMAND_CLASS instead of DATA_OUT_OF_RANGE".</summary>
    public string Detail { get; private set; }
    public int Count { get; private set; }
    public DateTime FirstSeen { get; }
    public DateTime LastSeen { get; private set; }

    public IReadOnlyCollection<UID> Devices
    {
        get
        {
            lock (_lock)
                return _devices.ToArray();
        }
    }

    internal ParameterAnomaly(ERDM_Parameter parameter, EParameterAnomaly kind)
    {
        Parameter = parameter;
        Kind = kind;
        FirstSeen = DateTime.UtcNow;
        LastSeen = FirstSeen;
    }

    internal void Add(UID uid, string detail)
    {
        lock (_lock)
        {
            _devices.Add(uid);
            Count++;
            LastSeen = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(detail))
                Detail = detail;
        }
    }

    private static string descriptionOf(EParameterAnomaly kind)
        => typeof(EParameterAnomaly).GetField(kind.ToString())?.GetCustomAttributes(typeof(DescriptionAttribute), false)
            .OfType<DescriptionAttribute>().FirstOrDefault()?.Description ?? kind.ToString();

    public override string ToString() => $"{Parameter}: {Kind} ({Count}x, {Devices.Count} device(s)){(Detail is null ? string.Empty : ": " + Detail)}";
}
