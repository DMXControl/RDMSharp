using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// SUPPORTED_PARAMETERS_ENHANCED (E1.20-2025): the supported parameters with the commands (GET, SET) the device supports for each.
/// The model of a remote device takes the commands that are not supported as such, without asking for them first.
/// </summary>
public sealed class SupportedParametersEnhancedModule : AbstractParameterIDModule
{
    private const string _moduleName = "SupportedParametersEnhanced";
    private const string _moduleDisplayName = "Supported Parameters Enhanced";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED };

    public override string DisplayName => _moduleDisplayName;

    private readonly RDMSupportedParameterEnhanced[] _generatedEntries;

    /// <summary>The parameters and their commands as the device lists them.</summary>
    public IReadOnlyList<RDMSupportedParameterEnhanced> Entries
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED, out object value) == true && value is RDMSupportedParameterEnhanced[] entries)
                return entries;
            return Array.Empty<RDMSupportedParameterEnhanced>();
        }
    }

    /// <summary>
    /// A generated device. Without <paramref name="entries"/> the list is made of the parameters of the device: GET and SET as their
    /// defines have them (a manufacturer specific parameter without a define is listed with GET).
    /// </summary>
    public SupportedParametersEnhancedModule(params RDMSupportedParameterEnhanced[] entries) : base(
        _moduleName,
        _moduleParameters)
    {
        _generatedEntries = entries is { Length: > 0 } ? entries : null;
    }
    public SupportedParametersEnhancedModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        device.setParameterValue(ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED, _generatedEntries ?? fromDefines(device));
    }

    private static RDMSupportedParameterEnhanced[] fromDefines(AbstractGeneratedRDMDevice device)
    {
        var entries = new List<RDMSupportedParameterEnhanced>();
        var packed = device.Modules?.OfType<PackedPidModule>().FirstOrDefault();
        foreach (var parameter in device.Parameters.OrderBy(p => (ushort)p))
        {
            bool get = true, set = false;
            try
            {
                if (MetadataFactory.GetDefine(new ParameterBag(parameter, device.UID.ManufacturerID, device.DeviceModelID, device.SoftwareVersionID)) is { } define)
                {
                    get = define.GetRequest.HasValue;
                    set = define.SetRequest.HasValue;
                }
            }
            catch (Exception)
            {
                // no define: listed with GET
            }
            if (packed is null)
                entries.Add(new RDMSupportedParameterEnhanced(parameter, get, set));
            else
            {
                var (subGet, subSet, indexGet, indexSet) = packed.PackedSupport(device, parameter, get, set);
                entries.Add(new RDMSupportedParameterEnhanced((ushort)parameter, get, set, subGet, subSet, indexGet, indexSet));
            }
        }
        return entries.ToArray();
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.SUPPORTED_PARAMETERS_ENHANCED)
            OnPropertyChanged(nameof(Entries));
    }
}
