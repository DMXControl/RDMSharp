using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// POWER_ON_SELF_TEST (E1.37-1 3.11): whether the device runs its self test when it is switched on.
/// 0x00 = disabled, 0x01 = enabled, other values are rejected.
/// </summary>
public sealed class PowerOnSelfTestModule : AbstractSimpleNumericParameterIDModule<byte>
{
    private const string _moduleName = "PowerOnSelfTest";
    private const string _moduleDisplayName = "Power On Self Test";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.POWER_ON_SELF_TEST;
    public const byte Disabled = 0x00;
    public const byte Enabled = 0x01;

    public sealed override string DisplayName => _moduleDisplayName;

    /// <summary><c>true</c> if the device tests itself at power on, <c>null</c> until known.</summary>
    public bool? IsEnabled => base.Value is byte value ? value != Disabled : null;

    public PowerOnSelfTestModule(bool enabled = true) : base(
        enabled ? Enabled : Disabled,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }
    public PowerOnSelfTestModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (string.Equals(nameof(Value), propertyName))
            OnPropertyChanged(nameof(IsEnabled));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ModuleParameter && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }
    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (ParentGeneratedDevice is not null && message.Parameter == ModuleParameter && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.PDL != 1 || message.Value is not byte value)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (value != Disabled && value != Enabled)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            return null; // valid, the generic handling stores it
        }
        return base.handleRequest(message);
    }

    /// <summary>Switches the self test at power on on or off.</summary>
    public async Task<bool> SetEnabled(bool enabled)
    {
        if (ParentGeneratedDevice is not null)
        {
            base.Value = enabled ? Enabled : Disabled;
            return true;
        }
        if (ParentRemoteDevice is null)
            return false;
        return await base.SetValue(enabled ? Enabled : Disabled);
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
