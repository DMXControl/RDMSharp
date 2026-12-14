using RDMSharp.PayloadObject;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// CONTROLLER_FLAG_SUPPORT (E1.20-2025): which flags of the controller the device understands, UTF-8 strings and ACK_TIMER in
/// steps of 1 ms.
/// </summary>
public sealed class ControllerFlagSupportModule : AbstractParameterIDModule
{
    private const string _moduleName = "ControllerFlagSupport";
    private const string _moduleDisplayName = "Controller Flag Support";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.CONTROLLER_FLAG_SUPPORT };

    public override string DisplayName => _moduleDisplayName;

    private readonly RDMControllerFlagSupport _generated;

    /// <summary>The flags the device understands, <c>null</c> until read.</summary>
    public RDMControllerFlagSupport Flags
        => ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, out object value) == true ? value as RDMControllerFlagSupport : null;

    public ControllerFlagSupportModule(bool unicode, bool hiResAckTimer) : base(
        _moduleName,
        _moduleParameters)
    {
        _generated = new RDMControllerFlagSupport(unicode, hiResAckTimer);
    }
    public ControllerFlagSupportModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        device.setParameterValue(ERDM_Parameter.CONTROLLER_FLAG_SUPPORT, _generated);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.CONTROLLER_FLAG_SUPPORT)
            OnPropertyChanged(nameof(Flags));
    }
}
