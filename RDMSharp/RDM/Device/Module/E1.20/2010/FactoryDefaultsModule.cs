using Microsoft.Extensions.Logging;
using RDMSharp.Metadata;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class FactoryDefaultsModule : AbstractParameterIDModule
{
    private const string _moduleName = "FactoryDefaults";
    private const string _moduleDisplayName = "Factory Defaults";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.FACTORY_DEFAULTS;

    public override string DisplayName => _moduleDisplayName;

    /// <summary>The user settings: a change of one of them means the device is no longer at its factory defaults.</summary>
    private static readonly ERDM_Parameter[] userSettings = new ERDM_Parameter[]
    {
        ERDM_Parameter.DMX_PERSONALITY,
        ERDM_Parameter.DMX_START_ADDRESS,
        ERDM_Parameter.DMX_STARTUP_MODE,
        ERDM_Parameter.DISPLAY_INVERT,
        ERDM_Parameter.PAN_INVERT,
        ERDM_Parameter.TILT_INVERT,
        ERDM_Parameter.DEVICE_UNIT_NUMBER,
        ERDM_Parameter.DEVICE_LABEL,
        ERDM_Parameter.CURVE,
        ERDM_Parameter.MODULATION_FREQUENCY,
        ERDM_Parameter.OUTPUT_RESPONSE_TIME,
        ERDM_Parameter.DISPLAY_LEVEL,
        ERDM_Parameter.IDENTIFY_TIMEOUT,
        ERDM_Parameter.MAXIMUM_LEVEL,
        ERDM_Parameter.MINIMUM_LEVEL,
        ERDM_Parameter.PAN_TILT_SWAP,
    };

    protected override IEnumerable<ERDM_Parameter> ObservedParameters => userSettings.Append(_moduleParameter);

    /// <summary>The first value of each user setting of the generated device: the value it is built with, its factory default.</summary>
    private readonly ConcurrentDictionary<ERDM_Parameter, object> factoryValues = new ConcurrentDictionary<ERDM_Parameter, object>();

    private bool factoryDefaults;
    public bool FactoryDefaults
    {
        get
        {
            return factoryDefaults;
        }
        private set
        {
            if (value == factoryDefaults)
                return;

            factoryDefaults = value;
            OnPropertyChanged(nameof(FactoryDefaults));
        }
    }

    public FactoryDefaultsModule() : base(
        _moduleName,
        _moduleParameter)
    {
    }
    public FactoryDefaultsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        // the modules before this one already set their values
        foreach (var parameter in userSettings)
            if (device.TryGetParameterValue(parameter, out object value) && value is not null)
                factoryValues.TryAdd(parameter, value);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.FACTORY_DEFAULTS, false);
        this.FactoryDefaults = false;
    }
    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (this.ParentGeneratedDevice is not null && Array.IndexOf(userSettings, parameter) >= 0)
        {
            // the first value of a module after this one is its factory default as well
            if (newValue is not null && index is null)
                factoryValues.TryAdd(parameter, newValue);
            if (!restoring)
            {
                ParentGeneratedDevice.setParameterValue(ERDM_Parameter.FACTORY_DEFAULTS, false);
                this.FactoryDefaults = false;
            }
        }
        switch (parameter)
        {
            case ERDM_Parameter.FACTORY_DEFAULTS when newValue is bool _factoryDefaults:
                this.FactoryDefaults = _factoryDefaults;
                break;
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (parameter == ERDM_Parameter.FACTORY_DEFAULTS && command == ERDM_Command.SET_COMMAND)
            return true;

        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        switch (message.Parameter)
        {
            case ERDM_Parameter.FACTORY_DEFAULTS when message.Command is ERDM_Command.SET_COMMAND:
                if (message.Value is not null)
                    return new RDMMessage(ERDM_NackReason.FORMAT_ERROR)
                    {
                        SourceUID = message.DestUID,
                        DestUID = message.SourceUID,
                        Command = ERDM_Command.SET_COMMAND_RESPONSE,
                        Parameter = message.Parameter
                    };

                try
                {
#if DEBUG
                    if (message.SourceUID.Equals(new UID(0xeeee, 0xf0f0f0f0)))
                        throw new System.Exception("Simulated hardware fault for testing purposes.");
#endif
                    restoreFactoryDefaults();
                    return new RDMMessage()
                    {
                        SourceUID = message.DestUID,
                        DestUID = message.SourceUID,
                        Command = ERDM_Command.SET_COMMAND_RESPONSE,
                        Parameter = message.Parameter
                    };
                }
                catch (Exception ex)
                {
                    Logger?.LogError(ex);
                }
                break;
            default:
                break;
        }
        return new RDMMessage(ERDM_NackReason.HARDWARE_FAULT)
        {
            SourceUID = message.DestUID,
            DestUID = message.SourceUID,
            Command = message.Command | ERDM_Command.RESPONSE,
            Parameter = message.Parameter
        };
    }

    public async Task<bool> SetFactoryDefaults()
    {
        if (ParentRemoteDevice is not null)
        {
            ParameterBag parameterBag = new ParameterBag(ERDM_Parameter.FACTORY_DEFAULTS);
            PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.SET_COMMAND, this.ParentDevice.UID, this.ParentDevice.Subdevice, parameterBag);
            await ParentRemoteDevice.runPeerToPeerProcess(ptpProcess);
            if (ptpProcess.State == PeerToPeerProcess.EPeerToPeerProcessState.Finished)
            {
                // the device reads all values again, FACTORY_DEFAULTS too (AbstractRemoteRDMDevice.afterSet)
                this.FactoryDefaults = true;
                return true;
            }
        }
        else if (ParentGeneratedDevice is not null)
        {
            restoreFactoryDefaults();
            return true;
        }
        return false;
    }

    private volatile bool restoring;

    /// <summary>
    /// E1.20 10.5.6: the device sets its user settings back to the factory defaults. Every module sets back what it knows
    /// (<see cref="AbstractParameterIDModule.RestoreFactoryDefault"/>), a user setting no module set back gets the value the device was built with.
    /// </summary>
    private void restoreFactoryDefaults()
    {
        var device = ParentGeneratedDevice;
        restoring = true;
        try
        {
            foreach (var module in device.Modules.OfType<AbstractParameterIDModule>())
            {
                if (ReferenceEquals(module, this))
                    continue;
                try
                {
                    module.RestoreFactoryDefault();
                }
                catch (Exception ex)
                {
                    Logger?.LogError(ex, $"Error restoring the factory default of module {module.Name}");
                }
            }
            foreach (var pair in factoryValues)
            {
                if (device.TryGetParameterValue(pair.Key, out object current) && Equals(current, pair.Value))
                    continue;
                device.setParameterValue(pair.Key, pair.Value);
            }
        }
        finally
        {
            restoring = false;
        }
        device.setParameterValue(ERDM_Parameter.FACTORY_DEFAULTS, true);
        this.FactoryDefaults = true;
    }
}