using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// SUB_DEVICE_STATUS_REPORT_THRESHOLD (E1.20 10.3.4): from which status type on a sub device reports its status messages
/// (ADVISORY: all, WARNING: warnings and errors, ERROR: errors only). A parameter of sub devices only.
/// <list type="bullet">
/// <item>Generated sub device: the <see cref="StatusMessagesModule"/> of the same device answers only the messages from the threshold on;
/// a new threshold applies to the messages it already has.</item>
/// <item>Remote sub device: reads and sets the threshold.</item>
/// </list>
/// </summary>
public sealed class SubDeviceStatusReportThresholdModule : AbstractSimpleEnumParameterIDModule<ERDM_Status>
{
    private const string _moduleName = "SubDeviceStatusReportThreshold";
    private const string _moduleDisplayName = "Sub-Device Status Report Threshold";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.SUB_DEVICE_STATUS_REPORT_THRESHOLD;

    public sealed override string DisplayName => _moduleDisplayName;

    public ERDM_Status? Threshold
    {
        get
        {
            return base.Value;
        }
        set
        {
            base.Value = value;
        }
    }

    /// <param name="initialThreshold">ADVISORY: the sub device reports all its messages.</param>
    public SubDeviceStatusReportThresholdModule(ERDM_Status initialThreshold = ERDM_Status.ADVISORY) : base(
        initialThreshold,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }
    public SubDeviceStatusReportThresholdModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }

    /// <summary>Whether a message of <paramref name="type"/> is reported (a cleared message by the type it had).</summary>
    public bool Reports(ERDM_Status type)
        => (byte)(type & ~ERDM_Status.CLEARED) >= (byte)(Threshold ?? ERDM_Status.ADVISORY);

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        base.ParameterChanged(parameter, newValue, index);
        if (parameter == ModuleParameter)
            ParentGeneratedDevice?.Modules.OfType<StatusMessagesModule>().FirstOrDefault()?.Publish();
    }

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (string.Equals(nameof(Value), propertyName))
            OnPropertyChanged(nameof(Threshold));
    }

    public async Task<bool> SetThreshold(ERDM_Status threshold)
    {
        return await base.SetValue(threshold);
    }
}
