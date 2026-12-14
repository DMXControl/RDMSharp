using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Linq;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// QUEUED_MESSAGE_SENSOR_SUBSCRIBE (E1.20-2025): the sensors whose values the device reports by queued messages, so they need not be
/// polled. A generated device with this module queues a changed SENSOR_VALUE only for these sensors; a remote device polls them
/// only seldom (<see cref="GlobalTimers.SubscribedSensorUpdateTime"/>), as a fallback if a message gets lost.
/// </summary>
public sealed class QueuedMessageSensorSubscribeModule : AbstractParameterIDModule
{
    private const string _moduleName = "QueuedMessageSensorSubscribe";
    private const string _moduleDisplayName = "Queued Message Sensor Subscribe";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE };

    public override string DisplayName => _moduleDisplayName;

    private readonly byte[] _requested;
    private byte[] _generated = Array.Empty<byte>();

    /// <summary>The numbers of the sensors reported by queued messages, empty until read or if there are none.</summary>
    public byte[] Sensors
        => ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE, out object value) == true && value is byte[] sensors
            ? sensors : Array.Empty<byte>();

    /// <summary>The description of a sensor (SENSOR_DEFINITION), <c>null</c> if not known.</summary>
    public string SensorName(byte sensor)
    {
        if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.SENSOR_DEFINITION, out object value) == true
            && value is ConcurrentDictionary<object, object> dict && dict.TryGetValue(sensor, out object definition)
            && definition is RDMSensorDefinition d && !string.IsNullOrWhiteSpace(d.Description))
            return d.Description;
        return null;
    }

    /// <summary>A generated device that reports all of its sensors (of its <see cref="SensorsModule"/>) by queued messages.</summary>
    public QueuedMessageSensorSubscribeModule() : base(
        _moduleName,
        _moduleParameters)
    {
        _requested = null;
    }
    /// <summary>A generated device that reports <paramref name="sensors"/> by queued messages; numbers it has no sensor for are left out.</summary>
    public QueuedMessageSensorSubscribeModule(params byte[] sensors) : base(
        _moduleName,
        _moduleParameters)
    {
        _requested = (sensors ?? Array.Empty<byte>()).Distinct().ToArray();
    }

    /// <summary>Whether the value of <paramref name="sensor"/> comes by queued messages.</summary>
    public bool IsSubscribed(byte sensor)
        => ParentGeneratedDevice is not null ? Array.IndexOf(_generated, sensor) >= 0 : Array.IndexOf(Sensors, sensor) >= 0;
    public QueuedMessageSensorSubscribeModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        var existing = device.Sensors?.Keys ?? Enumerable.Empty<byte>();
        _generated = (_requested is null ? existing : _requested.Intersect(existing)).OrderBy(s => s).ToArray();
        device.setParameterValue(ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE, _generated);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.QUEUED_MESSAGE_SENSOR_SUBSCRIBE)
            OnPropertyChanged(nameof(Sensors));
    }
}
