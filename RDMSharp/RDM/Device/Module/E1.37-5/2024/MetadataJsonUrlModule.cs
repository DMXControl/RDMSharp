using System;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// METADATA_JSON_URL (E1.37-5 5.5): where the JSON defines of the manufacturer specific parameters of the device can be downloaded.
/// GET only. A URL longer than one packet is sent with ACK_OVERFLOW.
/// </summary>
public sealed class MetadataJsonUrlModule : AbstractSimpleStringParameterIDModule
{
    private const string _moduleName = "MetadataJsonUrl";
    private const string _moduleDisplayName = "Metadata JSON URL";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.METADATA_JSON_URL;

    public override string DisplayName => _moduleDisplayName;

    public string MetadataJsonUrl
    {
        get
        {
            return base.Value;
        }
    }

    public MetadataJsonUrlModule(string metadataJsonUrl) : base(
        validate(metadataJsonUrl),
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET)
    {
    }
    public MetadataJsonUrlModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET)
    {
    }

    private static string validate(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("The URL must not be empty.", nameof(url));
        return url;
    }

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (string.Equals(nameof(Value), propertyName))
            OnPropertyChanged(nameof(MetadataJsonUrl));
    }
}
