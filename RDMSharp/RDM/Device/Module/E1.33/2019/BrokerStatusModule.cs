using RDMSharp.PayloadObject;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// BROKER_STATUS (E1.33 7.6.4): the state of a Broker: DISABLED, ACTIVE or STANDBY (another Broker serves the Scope), and whether it can
/// be switched by SET. A SET takes DISABLED or ACTIVE; STANDBY is answered with DATA_OUT_OF_RANGE, a SET of a Broker that does not allow it
/// with UNSUPPORTED_COMMAND_CLASS.
/// </summary>
public sealed class BrokerStatusModule : AbstractParameterIDModule
{
    private const string _moduleName = "BrokerStatus";
    private const string _moduleDisplayName = "Broker Status";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.BROKER_STATUS };

    public override string DisplayName => _moduleDisplayName;

    private readonly object sync = new object();
    private GetBrokerStatusResponse _status;

    /// <summary>The state and whether it can be set, <c>null</c> until known.</summary>
    public GetBrokerStatusResponse Status
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.BROKER_STATUS, out object value) == true && value is GetBrokerStatusResponse status)
                return status;
            return ParentRemoteDevice is null ? _status : null;
        }
    }
    public ERDM_BrokerStatus? State => Status?.BrokerStatus;
    public bool SetAllowed => Status?.SetAllowed ?? false;

    /// <param name="setAllowed">The state can be switched by SET.</param>
    /// <param name="state">The state at start.</param>
    public BrokerStatusModule(bool setAllowed, ERDM_BrokerStatus state = ERDM_BrokerStatus.ACTIVE) : base(
        _moduleName,
        _moduleParameters)
    {
        _status = new GetBrokerStatusResponse(setAllowed, state);
    }
    public BrokerStatusModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        lock (sync)
            device.setParameterValue(ERDM_Parameter.BROKER_STATUS, _status);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.BROKER_STATUS)
        {
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(State));
            OnPropertyChanged(nameof(SetAllowed));
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.BROKER_STATUS && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.BROKER_STATUS && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.PDL != 1 || message.Value is not ERDM_BrokerStatus state)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (!_status.SetAllowed)
                return response(message, ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);
            if (state != ERDM_BrokerStatus.DISABLED && state != ERDM_BrokerStatus.ACTIVE)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            setState(state);
            return response(message);
        }
        return base.handleRequest(message);
    }

    private void setState(ERDM_BrokerStatus state)
    {
        lock (sync)
        {
            _status = new GetBrokerStatusResponse(_status.SetAllowed, state);
            ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.BROKER_STATUS, _status);
        }
    }

    /// <summary>A generated Broker changes its state by itself, e.g. to STANDBY when another Broker serves the Scope.</summary>
    public bool ChangeState(ERDM_BrokerStatus state)
    {
        if (ParentGeneratedDevice is null)
            return false;
        setState(state);
        return true;
    }

    /// <summary>Enables (ACTIVE) or disables (DISABLED) the Broker of a remote device; only if it allows the SET.</summary>
    public async Task<bool> SetActive(bool active)
    {
        var state = active ? ERDM_BrokerStatus.ACTIVE : ERDM_BrokerStatus.DISABLED;
        if (ParentGeneratedDevice is not null)
            return ChangeState(state);
        if (ParentRemoteDevice is null)
            return false;
        return await ParentRemoteDevice.SetParameter(ERDM_Parameter.BROKER_STATUS, state);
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
}
