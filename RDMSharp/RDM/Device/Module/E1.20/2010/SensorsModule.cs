using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class SensorsModule : AbstractParameterIDModule
{
    private const string _moduleName = "Sensors";
    private const string _moduleDisplayName = "Sensors";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
            ERDM_Parameter.SENSOR_DEFINITION,
            ERDM_Parameter.SENSOR_VALUE,
            ERDM_Parameter.RECORD_SENSORS,
            ERDM_Parameter.SENSOR_UNIT_CUSTOM,
            ERDM_Parameter.SENSOR_TYPE_CUSTOM
    };

    public override string DisplayName => _moduleDisplayName;

    /// <summary>The sensor number that means all sensors of the device (RECORD_SENSORS, SENSOR_VALUE SET).</summary>
    public const byte AllSensors = 0xFF;

    private readonly ConcurrentDictionary<byte, Sensor> sensors = new ConcurrentDictionary<byte, Sensor>();
    /// <summary>
    /// The sensors of the device: of a generated device those the module was built with, of a remote device those the device read
    /// (SENSOR_DEFINITION / SENSOR_VALUE).
    /// </summary>
    public IReadOnlyDictionary<byte, Sensor> Sensors
    {
        get
        {
            if (ParentRemoteDevice is not null)
                return ParentRemoteDevice.Sensors ?? sensors.AsReadOnly();
            return sensors.AsReadOnly();
        }
    }

    private ConcurrentDictionary<object, object> sensorDef = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> sensorValue = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> sensorUnit;
    private ConcurrentDictionary<object, object> sensorType;

    public SensorsModule(params Sensor[] sensors) : base(
        _moduleName,
        getSupportedParameters(sensors))
    {
        if (sensors is null)
            throw new ArgumentNullException(nameof(sensors), "Sensors cannot be null.");
        if (sensors.Length == 0)
            throw new ArgumentException("Sensors cannot be empty.", nameof(sensors));

        foreach (var sensor in sensors)
        {
            if (!this.sensors.TryAdd(sensor.SensorId, sensor))
                throw new ArgumentException($"Sensor with ID {sensor.SensorId} already exists in the SensorsModule.");

            if (!sensorDef.TryAdd(sensor.SensorId, (RDMSensorDefinition)sensor))
                throw new Exception($"{sensor.SensorId} already used as {nameof(RDMSensorDefinition)}");

            if (!sensorValue.TryAdd(sensor.SensorId, (RDMSensorValue)sensor))
                throw new Exception($"{sensor.SensorId} already used as {nameof(RDMSensorValue)}");

            // E1.37-5 4.18/4.19: the custom defines are asked for by the unit or type (0x80-0xFF), not by the sensor; sensors
            // sharing a custom unit or type share its define
            if (sensor.CustomUnit is not null)
            {
                if (sensorUnit is null)
                    sensorUnit = new ConcurrentDictionary<object, object>();
                sensorUnit.TryAdd(sensor.CustomUnit.Id, sensor.CustomUnit);
            }
            if (sensor.CustomType is not null)
            {
                if (sensorType is null)
                    sensorType = new ConcurrentDictionary<object, object>();
                sensorType.TryAdd(sensor.CustomType.Id, sensor.CustomType);
            }

            sensor.PropertyChanged += Sensor_PropertyChanged;
        }
    }
    public SensorsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnRemoteParentDeviceChanged(AbstractRemoteRDMDevice device)
    {
        // the sensors are kept by the remote device, the module passes on when they change
        device.PropertyChanged += RemoteDevice_PropertyChanged;
    }

    private void RemoteDevice_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AbstractRDMDevice.Sensors))
            OnPropertyChanged(nameof(Sensors));
    }

    protected override void OnDispose()
    {
        foreach (var sensor in sensors.Values)
            sensor.PropertyChanged -= Sensor_PropertyChanged;
        if (ParentRemoteDevice is not null)
            ParentRemoteDevice.PropertyChanged -= RemoteDevice_PropertyChanged;
    }

    /// <summary>The device can keep a recorded value (RECORD_SENSORS in its supported parameters; remote).</summary>
    public bool CanRecord => ParentRemoteDevice?.DeviceModel?.GetSupportedNonBlueprintParameters()?.Any(p => p.Parameter == ERDM_Parameter.RECORD_SENSORS) ?? false;

    /// <summary>
    /// RECORD_SENSORS (E1.20 10.7.3): the device keeps the present value of the sensor as its recorded value (remote). The values are read
    /// again afterwards.
    /// </summary>
    /// <param name="sensorId">The sensor, <see cref="AllSensors"/> for all of them.</param>
    public async Task<bool> RecordSensors(byte sensorId = AllSensors)
        => await setAndReadAgain(ERDM_Parameter.RECORD_SENSORS, sensorId);

    /// <summary>
    /// SET SENSOR_VALUE (E1.20 10.7.2): the device resets the lowest, highest and recorded value of the sensor to its present value (remote).
    /// The answer of one sensor is its new value; for <see cref="AllSensors"/> the values are read again.
    /// </summary>
    /// <param name="sensorId">The sensor, <see cref="AllSensors"/> for all of them.</param>
    public async Task<bool> ResetSensors(byte sensorId = AllSensors)
        => await setAndReadAgain(ERDM_Parameter.SENSOR_VALUE, sensorId);

    private async Task<bool> setAndReadAgain(ERDM_Parameter parameter, byte sensorId)
    {
        if (ParentRemoteDevice is null)
            return false;
        if (!await ParentRemoteDevice.SetParameter(parameter, sensorId))
            return false;
        ParentRemoteDevice.RefreshSoon(ERDM_Parameter.SENSOR_VALUE);
        return true;
    }

    private static ERDM_Parameter[] getSupportedParameters(Sensor[] sensors)
    {
        List<ERDM_Parameter> supportedParameters = new List<ERDM_Parameter>
        {
            ERDM_Parameter.SENSOR_DEFINITION,
            ERDM_Parameter.SENSOR_VALUE
        };
        if (sensors.Any(s => s.RecordedValueSupported))
            supportedParameters.Add(ERDM_Parameter.RECORD_SENSORS);

        if (sensors.Any(s => ((byte)s.Unit) >= 0x80))
            supportedParameters.Add(ERDM_Parameter.SENSOR_UNIT_CUSTOM);

        if (sensors.Any(s => ((byte)s.Type) >= 0x80))
            supportedParameters.Add(ERDM_Parameter.SENSOR_TYPE_CUSTOM);

        return supportedParameters.ToArray();
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SENSOR_DEFINITION, sensorDef);
        this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SENSOR_VALUE, sensorValue);
        if (sensorUnit is not null)
            this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SENSOR_UNIT_CUSTOM, sensorUnit);
        if (sensorType is not null)
            this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SENSOR_TYPE_CUSTOM, sensorType);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
    }
    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is null)
            return base.IsHandlingParameter(parameter, command);

        // RECORD_SENSORS is only a parameter of the device if one of its sensors can record a value; otherwise the device
        // answers it as an unknown PID
        if (parameter == ERDM_Parameter.RECORD_SENSORS)
            return command == ERDM_Command.SET_COMMAND && SupportedParameters.Contains(ERDM_Parameter.RECORD_SENSORS);

        // the reset of a sensor (E1.20 10.7.2) changes the sensor, not the value the device keeps for SENSOR_VALUE
        if (parameter == ERDM_Parameter.SENSOR_VALUE && command == ERDM_Command.SET_COMMAND)
            return true;

        return base.IsHandlingParameter(parameter, command);
    }

    /// <summary>
    /// SET SENSOR_VALUE (E1.20 10.7.2): resets the lowest, highest and recorded value of the sensor to its present value. The answer
    /// is the new value of the sensor, for all sensors (0xFF) the sensor number and zeros. An unknown sensor is a NACK and changes nothing.
    /// </summary>
    private RDMMessage handleResetSensor(RDMMessage message)
    {
        if (message.Value is not byte sensorId)
            return response(message, ERDM_NackReason.FORMAT_ERROR);

        RDMSensorValue answerValue;
        if (sensorId == AllSensors)
        {
            foreach (var sensor in sensors.Values)
                sensor.ResetValues();
            answerValue = new RDMSensorValue(AllSensors);
        }
        else if (sensors.TryGetValue(sensorId, out var sensor))
        {
            sensor.ResetValues();
            answerValue = (RDMSensorValue)sensor;
        }
        else
            return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);

        var answer = response(message);
        answer.ParameterData = answerValue.ToPayloadData();
        return answer;
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.SourceUID = request.DestUID;
        message.DestUID = request.SourceUID;
        message.SubDevice = request.SubDevice;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        message.Parameter = request.Parameter;
        return message;
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.SENSOR_VALUE && message.Command == ERDM_Command.SET_COMMAND)
            return handleResetSensor(message);

        if (message.Parameter == ERDM_Parameter.RECORD_SENSORS)
            if (message.Command == ERDM_Command.SET_COMMAND)
            {
                if (message.Value is byte sensorID)
                {
                    try
                    {
                        if (sensorID == 0xff)// Broadcast
                            foreach (var sensor in sensors.Values)
                                sensor.RecordValue();
                        else if (sensors.ContainsKey(sensorID))
                            sensors[sensorID].RecordValue();
                        else
                        {
                            return new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE)
                            {
                                DestUID = message.SourceUID,
                                SourceUID = message.DestUID,
                                Parameter = message.Parameter,
                                Command = ERDM_Command.SET_COMMAND_RESPONSE
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger?.LogError(ex);
                        return new RDMMessage(ERDM_NackReason.HARDWARE_FAULT)
                        {
                            DestUID = message.SourceUID,
                            SourceUID = message.DestUID,
                            Parameter = message.Parameter,
                            Command = ERDM_Command.SET_COMMAND_RESPONSE
                        };
                    }
                    return new RDMMessage()
                    {
                        DestUID = message.SourceUID,
                        SourceUID = message.DestUID,
                        Parameter = message.Parameter,
                        Command = ERDM_Command.SET_COMMAND_RESPONSE,
                    };
                }
                return new RDMMessage(ERDM_NackReason.FORMAT_ERROR)
                {
                    DestUID = message.SourceUID,
                    SourceUID = message.DestUID,
                    Parameter = message.Parameter,
                    Command = ERDM_Command.SET_COMMAND_RESPONSE
                };
            }
            else
                return new RDMMessage(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS)
                {
                    DestUID = message.SourceUID,
                    SourceUID = message.DestUID,
                    Parameter = message.Parameter,
                    Command = message.Command | ERDM_Command.RESPONSE
                };
        return base.handleRequest(message);
    }
    private void Sensor_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (sender is not Sensor sensor)
            return;

        switch (e.PropertyName)
        {
            case nameof(Sensor.Type):
            case nameof(Sensor.Unit):
            case nameof(Sensor.Prefix):
            case nameof(Sensor.RangeMaximum):
            case nameof(Sensor.RangeMinimum):
            case nameof(Sensor.NormalMaximum):
            case nameof(Sensor.NormalMinimum):
            case nameof(Sensor.LowestHighestValueSupported):
            case nameof(Sensor.RecordedValueSupported):
                sensorDef.AddOrUpdate(sensor.SensorId, (RDMSensorDefinition)sensor, (o1, o2) => (RDMSensorDefinition)sensor);
                this.ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.SENSOR_DEFINITION, sensorDef, sensor.SensorId);
                OnPropertyChanged(nameof(Sensors));
                break;
            case nameof(Sensor.PresentValue):
            case nameof(Sensor.LowestValue):
            case nameof(Sensor.HighestValue):
            case nameof(Sensor.RecordedValue):
                sensorValue.AddOrUpdate(sensor.SensorId, (RDMSensorValue)sensor, (o1, o2) => (RDMSensorValue)sensor);
                this.ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.SENSOR_VALUE, sensorValue, sensor.SensorId);
                OnPropertyChanged(nameof(Sensors));
                break;
        }
    }
}