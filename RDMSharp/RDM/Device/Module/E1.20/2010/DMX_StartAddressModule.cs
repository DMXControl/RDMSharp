using System;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class DMX_StartAddressModule : AbstractParameterIDModule
{
    private const string _moduleName = "DMX_StartAddress";
    private const string _moduleDisplayName = "DMX Start-Address";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.DMX_START_ADDRESS;

    public override string DisplayName => _moduleDisplayName;

    private ushort _dmxAddress;
    /// <summary>The address the device was built with, its factory default (E1.20 10.5.6).</summary>
    private readonly ushort _factoryAddress;
    public ushort? DMXAddress
    {
        get
        {
            if (ParentDevice is null)
                return _dmxAddress;
            object res;
            if (ParentDevice.TryGetParameterValue(ERDM_Parameter.DMX_START_ADDRESS, out res))
                return (ushort?)res;
            // a remote device that did not answer yet: unknown, not 0
            if (ParentRemoteDevice is not null)
                return null;
            return _dmxAddress;
        }
        set
        {
            if (!value.HasValue)
                throw new ArgumentNullException(nameof(value), $"The DMX start address can't be null if {ERDM_Parameter.DMX_START_ADDRESS} is supported");
            if (value.Value == 0)
                throw new ArgumentOutOfRangeException(nameof(value), $"The DMX start address can't be 0 if {ERDM_Parameter.DMX_START_ADDRESS} is supported");
            if (value.Value > 512)
                throw new ArgumentOutOfRangeException(nameof(value), "The DMX start address can't be greater then 512");

            _dmxAddress = value.Value;
            if (ParentGeneratedDevice is not null)
                ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DMX_START_ADDRESS, value);

            if (ParentRemoteDevice is not null)
                RunSafe(() => SetDMXAddress(value.Value));
        }
    }

    /// <summary>
    /// The DMX footprint of a generated device in its current personality; a device without personalities has none (0).
    /// </summary>
    private ushort generatedFootprint
        => ParentGeneratedDevice?.Modules.OfType<DMX_PersonalityModule>().FirstOrDefault()?.CurrentPersonality?.SlotCount ?? 0;

    /// <summary>The start address a generated device answers: 0xFFFF without a footprint (E1.20-2025 10.6.3).</summary>
    internal ushort AnsweredAddress => generatedFootprint == 0 ? ushort.MaxValue : (DMXAddress ?? _dmxAddress);
    public DMX_StartAddressModule(ushort dmxAddress) : base(
        _moduleName,
        _moduleParameter)
    {
        _dmxAddress = dmxAddress;
        _factoryAddress = dmxAddress;
    }
    public DMX_StartAddressModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        this.DMXAddress = _dmxAddress;
    }

    /// <summary>SET FACTORY_DEFAULTS (E1.20 10.5.6): the address the device was built with.</summary>
    protected internal override void RestoreFactoryDefault()
    {
        if (ParentGeneratedDevice is not null && _factoryAddress is >= 1 and <= 512)
            this.DMXAddress = _factoryAddress;
    }
    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.DMX_START_ADDRESS:
                OnPropertyChanged(nameof(DMXAddress));
                break;
        }
    }
    /// <summary>
    /// E1.20-2025 10.6.3: a device with a footprint of 0 answers a GET with 0xFFFF and a SET with DATA_OUT_OF_RANGE; with a footprint the
    /// device answers from the value it keeps.
    /// </summary>
    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.DMX_START_ADDRESS
            && (command == ERDM_Command.GET_COMMAND || command == ERDM_Command.SET_COMMAND))
            return generatedFootprint == 0;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter != ERDM_Parameter.DMX_START_ADDRESS)
            return base.handleRequest(message);
        var answer = message.Command == ERDM_Command.SET_COMMAND
            ? new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE)
            : new RDMMessage { ParameterData = Tools.ValueToData(ushort.MaxValue) };
        answer.SourceUID = message.DestUID;
        answer.DestUID = message.SourceUID;
        answer.SubDevice = message.SubDevice;
        answer.Command = message.Command | ERDM_Command.RESPONSE;
        answer.Parameter = message.Parameter;
        return answer;
    }

    public async Task<bool> SetDMXAddress(ushort dmxAddress)
    {
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.DMX_START_ADDRESS, dmxAddress);
        if (ParentGeneratedDevice is not null && dmxAddress >= 1 && dmxAddress <= 512)
        {
            DMXAddress = dmxAddress;
            return true;
        }
        return false;
    }
}