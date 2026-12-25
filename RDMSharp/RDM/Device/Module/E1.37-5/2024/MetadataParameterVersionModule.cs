using RDMSharp.PayloadObject;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// METADATA_PARAMETER_VERSION (E1.37-5 5.3): the version of the define of a manufacturer specific parameter; a controller that keeps a
/// define (e.g. from METADATA_JSON) sees by it whether the device describes the parameter anew. GET with the PID of the parameter.
/// <list type="bullet">
/// <item>Generated device: answers the given versions; a parameter without one is answered with DATA_OUT_OF_RANGE.</item>
/// <item>Remote device: the versions the device answered (<see cref="Versions"/>) and <see cref="RequestVersion"/> for one parameter.</item>
/// </list>
/// </summary>
public sealed class MetadataParameterVersionModule : AbstractParameterIDModule
{
    private const string _moduleName = "MetadataParameterVersion";
    private const string _moduleDisplayName = "Metadata Parameter Version";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.METADATA_PARAMETER_VERSION;
    private const ushort MANUFACTURER_SPECIFIC_PID_MIN = 0x8000;
    private const ushort MANUFACTURER_SPECIFIC_PID_MAX = 0xFFDF;

    public override string DisplayName => _moduleDisplayName;

    private readonly RDMMetadataParameterVersion[] _generatedVersions = Array.Empty<RDMMetadataParameterVersion>();
    private readonly ConcurrentDictionary<ERDM_Parameter, ushort> _versions = new ConcurrentDictionary<ERDM_Parameter, ushort>();

    /// <summary>The version of the define of each parameter: given (generated) or answered (remote).</summary>
    public IReadOnlyDictionary<ERDM_Parameter, ushort> Versions => new Dictionary<ERDM_Parameter, ushort>(_versions);

    /// <summary>
    /// Generated device.
    /// </summary>
    /// <param name="versions">The version of the define of each manufacturer specific parameter of the device, one per parameter.</param>
    public MetadataParameterVersionModule(params RDMMetadataParameterVersion[] versions) : base(
        _moduleName,
        _moduleParameter)
    {
        versions ??= Array.Empty<RDMMetadataParameterVersion>();
        var used = new HashSet<ERDM_Parameter>();
        foreach (var version in versions)
        {
            ushort pid = (ushort)version.ParameterId;
            if (pid < MANUFACTURER_SPECIFIC_PID_MIN || pid > MANUFACTURER_SPECIFIC_PID_MAX)
                throw new ArgumentOutOfRangeException(nameof(versions), $"0x{pid:X4} is not a manufacturer specific parameter");
            if (!used.Add(version.ParameterId))
                throw new ArgumentException($"{version.ParameterId} has more than one version", nameof(versions));
            _versions[version.ParameterId] = version.Version;
        }
        _generatedVersions = versions.ToArray();
    }

    /// <summary>
    /// Remote device.
    /// </summary>
    public MetadataParameterVersionModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        if (_generatedVersions.Length == 0)
            return;

        // the index of a GET is the parameter the request is about (the PID of the request is an ERDM_Parameter)
        var versions = new ConcurrentDictionary<object, object>();
        foreach (var version in _generatedVersions)
            versions.TryAdd(version.ParameterId, version);

        device.setParameterValue(ERDM_Parameter.METADATA_PARAMETER_VERSION, versions);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (ParentRemoteDevice is null || parameter != _moduleParameter)
            return;
        switch (newValue)
        {
            case RDMMetadataParameterVersion version:
                keep(version);
                break;
            case IDictionary dictionary:
                foreach (var item in dictionary.Values)
                    if (item is RDMMetadataParameterVersion itemVersion)
                        keep(itemVersion);
                break;
        }
    }

    private void keep(RDMMetadataParameterVersion version)
    {
        _versions[version.ParameterId] = version.Version;
        OnPropertyChanged(nameof(Versions));
    }

    /// <summary>Asks the device for the version of the define of <paramref name="parameter"/> (remote); <c>null</c> without an answer.</summary>
    public async Task<ushort?> RequestVersion(ERDM_Parameter parameter)
    {
        if (ParentRemoteDevice is null)
            return null;
        if (await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, _moduleParameter, parameter) is not RDMMetadataParameterVersion version)
            return null;
        keep(version);
        return version.Version;
    }
}
