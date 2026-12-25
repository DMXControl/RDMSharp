namespace RDMSharp.RDM.Device.Module;

public abstract class AbstractSimpleParameterIDModule : AbstractParameterIDModule
{
    protected ERDM_Parameter ModuleParameter { get; private set; }

    public ERDM_CommandClass SupportedCommandClass { get; }

    /// <summary>The one parameter of the module.</summary>
    public ERDM_Parameter Parameter => ModuleParameter;
    /// <summary>The current value, read only and boxed (e.g. for a table with one column per module); <c>null</c> until it is known.</summary>
    public abstract object CurrentValue { get; }
    /// <summary>The current value as text (the label of the value, if it has one); <c>null</c> until it is known.</summary>
    public virtual string ValueText => CurrentValue?.ToString();

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == "Value")
        {
            base.OnPropertyChanged(nameof(CurrentValue));
            base.OnPropertyChanged(nameof(ValueText));
        }
    }

    /// <summary>
    /// Parameters of simple modules that are no user setting: counters and states of the device, which SET FACTORY_DEFAULTS does not
    /// revert (E1.20 10.5.6 reverts the settings, not the hours or the power state).
    /// </summary>
    private static readonly System.Collections.Generic.HashSet<ERDM_Parameter> notAFactorySetting = new System.Collections.Generic.HashSet<ERDM_Parameter>
    {
        ERDM_Parameter.DEVICE_HOURS, ERDM_Parameter.LAMP_HOURS, ERDM_Parameter.LAMP_STRIKES, ERDM_Parameter.LAMP_STATE,
        ERDM_Parameter.DEVICE_POWER_CYCLES, ERDM_Parameter.POWER_STATE, ERDM_Parameter.IDENTIFY_DEVICE, ERDM_Parameter.BURN_IN,
        ERDM_Parameter.SHIPPING_LOCK,
    };

    /// <summary>
    /// Whether SET FACTORY_DEFAULTS sets the value back to the initial one: a value a controller can set, that is a setting of the
    /// user and not a counter or state of the device.
    /// </summary>
    protected virtual bool IsFactoryDefaultSetting
        => SupportedCommandClass.HasFlag(ERDM_CommandClass.SET) && !notAFactorySetting.Contains(ModuleParameter);

    public AbstractSimpleParameterIDModule(string name, ERDM_Parameter supportedParameter, ERDM_CommandClass supportedCommandClass) : base(name, supportedParameter)
    {
        ModuleParameter = supportedParameter;
        SupportedCommandClass = supportedCommandClass;
    }
    public AbstractSimpleParameterIDModule(AbstractRemoteRDMDevice remoteDevice, string name, ERDM_Parameter supportedParameter, ERDM_CommandClass supportedCommandClass) : base(
        remoteDevice,
        name,
        supportedParameter)
    {
        ModuleParameter = supportedParameter;
        SupportedCommandClass = supportedCommandClass;
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (parameter == ModuleParameter)
        {
            if (command == ERDM_Command.GET_COMMAND && !SupportedCommandClass.HasFlag(ERDM_CommandClass.GET))
                return true;
            if (command == ERDM_Command.SET_COMMAND && !SupportedCommandClass.HasFlag(ERDM_CommandClass.SET))
                return true;
        }
        return base.IsHandlingParameter(parameter, command);
    }
    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if ((message.Command == ERDM_Command.GET_COMMAND && !SupportedCommandClass.HasFlag(ERDM_CommandClass.GET)) ||
           (message.Command == ERDM_Command.SET_COMMAND && !SupportedCommandClass.HasFlag(ERDM_CommandClass.SET)))
        {
            return new RDMMessage(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS)
            {
                SourceUID = message.DestUID,
                DestUID = message.SourceUID,
                Command = message.Command | ERDM_Command.RESPONSE,
                Parameter = message.Parameter
            };
        }
        return base.handleRequest(message);
    }
}