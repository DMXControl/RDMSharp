using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// SEARCH_DOMAIN (E1.33): the DNS domain in which the component looks for the broker with DNS-SD ("local." for mDNS, the default).
/// </summary>
public sealed class SearchDomainModule : AbstractSimpleStringParameterIDModule
{
    private const string _moduleName = "SearchDomain";
    private const string _moduleDisplayName = "Search Domain";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.SEARCH_DOMAIN;

    /// <summary>The search domain of E1.33 when none is set: multicast DNS.</summary>
    public const string DEFAULT_DOMAIN = "local.";
    /// <summary>The longest search domain E1.33 allows.</summary>
    public const int MAX_LENGTH = 231;

    public override string DisplayName => _moduleDisplayName;

    public string SearchDomain
    {
        get => base.Value;
        set => base.Value = value;
    }
    public SearchDomainModule(string searchDomain = DEFAULT_DOMAIN) : base(
        searchDomain,
        _moduleName,
        _moduleParameter,
        ERDM_CommandClass.GET | ERDM_CommandClass.SET)
    {
    }
    public SearchDomainModule(AbstractRemoteRDMDevice remoteDevice) : base(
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
            OnPropertyChanged(nameof(SearchDomain));
    }

    /// <summary>Sets the search domain of the remote device; an empty one means the default (<see cref="DEFAULT_DOMAIN"/>).</summary>
    public async Task<bool> SetSearchDomain(string searchDomain)
    {
        return await base.SetValue(string.IsNullOrWhiteSpace(searchDomain) ? DEFAULT_DOMAIN : searchDomain.Trim());
    }
}
