using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The name resolution and the route of E1.37-2: IPV4_DEFAULT_ROUTE, DNS_IPV4_NAME_SERVER (three, index 0 to 2), DNS_HOSTNAME and
/// DNS_DOMAIN_NAME.
/// <list type="bullet">
/// <item>A device can support a part of them only: the value of a parameter it does not support stays <c>null</c>.</item>
/// <item>A name server 0.0.0.0 is not configured.</item>
/// <item>On a generated device a hostname that is no valid label (1 to 63 letters, digits and '-', not at the start or the end),
/// a domain name longer than 231 characters or a name server index above 2 is answered with DATA_OUT_OF_RANGE.</item>
/// </list>
/// </summary>
public sealed class DnsModule : AbstractParameterIDModule
{
    private const string _moduleName = "DNS";
    private const string _moduleDisplayName = "DNS / Default Route";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.IPV4_DEFAULT_ROUTE,
        ERDM_Parameter.DNS_IPV4_NAME_SERVER,
        ERDM_Parameter.DNS_HOSTNAME,
        ERDM_Parameter.DNS_DOMAIN_NAME
    };

    public const byte NameServerCount = 3;
    public const int MaxHostnameLength = 63;
    public const int MaxDomainNameLength = 231;
    private static readonly Regex hostnamePattern = new Regex("^[a-zA-Z0-9]([a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?$", RegexOptions.CultureInvariant);

    public override string DisplayName => _moduleDisplayName;

    private readonly string _initialHostname;
    private readonly string _initialDomainName;
    private readonly GetSetIPv4DefaultRoute _initialDefaultRoute;
    private readonly IPv4Address[] _initialNameServers;
    private readonly ConcurrentDictionary<object, object> nameServerDict = new ConcurrentDictionary<object, object>();

    /// <summary>The host specific part of the name, <c>null</c> until known.</summary>
    public string Hostname => valueOf(ERDM_Parameter.DNS_HOSTNAME) as string;

    /// <summary>The domain the hostname is in, <c>null</c> until known.</summary>
    public string DomainName => valueOf(ERDM_Parameter.DNS_DOMAIN_NAME) as string;

    /// <summary>The default route and the interface it is on, <c>null</c> until known.</summary>
    public GetSetIPv4DefaultRoute DefaultRoute => valueOf(ERDM_Parameter.IPV4_DEFAULT_ROUTE) as GetSetIPv4DefaultRoute;

    /// <summary>The name servers known so far by their index (0 to 2), 0.0.0.0 is not configured.</summary>
    public IReadOnlyDictionary<byte, IPv4Address> NameServers
    {
        get
        {
            var result = new SortedDictionary<byte, IPv4Address>();
            if (valueOf(ERDM_Parameter.DNS_IPV4_NAME_SERVER) is ConcurrentDictionary<object, object> dict)
                foreach (var entry in dict.Values.OfType<GetSetIPv4NameServer>())
                    result[entry.NameServerIndex] = entry.IPAddress;
            return result;
        }
    }

    /// <param name="hostname">The host specific part of the name.</param>
    /// <param name="domainName">The domain, empty for none.</param>
    /// <param name="defaultRoute">The default route, none (interface 0, 0.0.0.0) if <c>null</c>.</param>
    /// <param name="nameServers">Up to three name servers, the missing ones are not configured.</param>
    public DnsModule(string hostname, string domainName = "", GetSetIPv4DefaultRoute defaultRoute = null, params IPv4Address[] nameServers) : base(
        _moduleName,
        _moduleParameters)
    {
        if (!IsValidHostname(hostname))
            throw new ArgumentOutOfRangeException(nameof(hostname), $"\"{hostname}\" is no valid hostname");
        if (!IsValidDomainName(domainName ?? string.Empty))
            throw new ArgumentOutOfRangeException(nameof(domainName), $"The domain name can have up to {MaxDomainNameLength} characters");
        if (nameServers is not null && nameServers.Length > NameServerCount)
            throw new ArgumentOutOfRangeException(nameof(nameServers), $"Up to {NameServerCount} name servers");
        _initialHostname = hostname;
        _initialDomainName = domainName ?? string.Empty;
        _initialDefaultRoute = defaultRoute ?? new GetSetIPv4DefaultRoute(0, IPv4Address.Empty);
        _initialNameServers = nameServers ?? Array.Empty<IPv4Address>();
    }
    public DnsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    /// <summary>A label of a host name: 1 to 63 letters, digits and '-', not at the start or the end.</summary>
    public static bool IsValidHostname(string hostname) => hostname is not null && hostname.Length <= MaxHostnameLength && hostnamePattern.IsMatch(hostname);

    /// <summary>Up to 231 ASCII characters, empty for none.</summary>
    public static bool IsValidDomainName(string domainName) => domainName is not null && domainName.Length <= MaxDomainNameLength && domainName.All(c => c < 0x80);

    private object valueOf(ERDM_Parameter parameter)
    {
        if (ParentDevice is null)
            return null;
        return ParentDevice.GetAllParameterValues().TryGetValue(parameter, out object value) ? value : null;
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        for (byte index = 0; index < NameServerCount; index++)
        {
            var address = index < _initialNameServers.Length ? _initialNameServers[index] : IPv4Address.Empty;
            nameServerDict[index] = new GetSetIPv4NameServer(index, address);
        }
        device.setParameterValue(ERDM_Parameter.DNS_IPV4_NAME_SERVER, nameServerDict);
        device.setParameterValue(ERDM_Parameter.DNS_HOSTNAME, _initialHostname);
        device.setParameterValue(ERDM_Parameter.DNS_DOMAIN_NAME, _initialDomainName);
        device.setParameterValue(ERDM_Parameter.IPV4_DEFAULT_ROUTE, _initialDefaultRoute);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.DNS_HOSTNAME:
                OnPropertyChanged(nameof(Hostname));
                break;
            case ERDM_Parameter.DNS_DOMAIN_NAME:
                OnPropertyChanged(nameof(DomainName));
                break;
            case ERDM_Parameter.IPV4_DEFAULT_ROUTE:
                OnPropertyChanged(nameof(DefaultRoute));
                break;
            case ERDM_Parameter.DNS_IPV4_NAME_SERVER:
                OnPropertyChanged(nameof(NameServers));
                break;
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (command == ERDM_Command.SET_COMMAND)
            switch (parameter)
            {
                case ERDM_Parameter.DNS_IPV4_NAME_SERVER:
                case ERDM_Parameter.DNS_HOSTNAME:
                case ERDM_Parameter.DNS_DOMAIN_NAME:
                    return true;
            }
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        switch (message.Parameter)
        {
            case ERDM_Parameter.DNS_IPV4_NAME_SERVER:
                if (message.Value is not GetSetIPv4NameServer nameServer)
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                if (nameServer.NameServerIndex >= NameServerCount)
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                setNameServer(nameServer);
                return response(message);

            case ERDM_Parameter.DNS_HOSTNAME:
                if (message.Value is not string hostname)
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                if (!IsValidHostname(hostname))
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.DNS_HOSTNAME, hostname);
                return response(message);

            case ERDM_Parameter.DNS_DOMAIN_NAME:
                string domainName = message.Value as string ?? (message.PDL == 0 ? string.Empty : null);
                if (domainName is null)
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                // a domain name is ASCII (E1.37-2 4.14, internationalized names in Punycode): the parser replaces other bytes, so the
                // bytes as received are checked, a name with them is not stored in a changed form
                if (message.ParameterData?.Any(b => b >= 0x80) == true || !IsValidDomainName(domainName))
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.DNS_DOMAIN_NAME, domainName);
                return response(message);
        }
        return base.handleRequest(message);
    }

    private void setNameServer(GetSetIPv4NameServer nameServer)
    {
        object index = nameServer.NameServerIndex;
        nameServerDict.AddOrUpdate(index, nameServer, (_, _) => nameServer);
        ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.DNS_IPV4_NAME_SERVER, nameServerDict, index);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.DestUID = request.SourceUID;
        message.SourceUID = request.DestUID;
        message.Parameter = request.Parameter;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        return message;
    }

    public async Task<bool> SetHostname(string hostname)
    {
        if (!IsValidHostname(hostname))
            throw new ArgumentOutOfRangeException(nameof(hostname), $"\"{hostname}\" is no valid hostname");
        if (ParentGeneratedDevice is not null)
        {
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DNS_HOSTNAME, hostname);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.DNS_HOSTNAME, hostname);
        return false;
    }

    public async Task<bool> SetDomainName(string domainName)
    {
        domainName ??= string.Empty;
        if (!IsValidDomainName(domainName))
            throw new ArgumentOutOfRangeException(nameof(domainName), $"The domain name can have up to {MaxDomainNameLength} characters");
        if (ParentGeneratedDevice is not null)
        {
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DNS_DOMAIN_NAME, domainName);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.DNS_DOMAIN_NAME, domainName);
        return false;
    }

    public async Task<bool> SetDefaultRoute(uint interfaceId, IPv4Address route)
    {
        var defaultRoute = new GetSetIPv4DefaultRoute(interfaceId, route);
        if (ParentGeneratedDevice is not null)
        {
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.IPV4_DEFAULT_ROUTE, defaultRoute);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.IPV4_DEFAULT_ROUTE, defaultRoute);
        return false;
    }

    /// <summary>Sets the name server of <paramref name="index"/> (0 to 2), 0.0.0.0 to remove it.</summary>
    public async Task<bool> SetNameServer(byte index, IPv4Address address)
    {
        if (index >= NameServerCount)
            throw new ArgumentOutOfRangeException(nameof(index), $"The index of a name server is 0 to {NameServerCount - 1}");
        var nameServer = new GetSetIPv4NameServer(index, address);
        if (ParentGeneratedDevice is not null)
        {
            setNameServer(nameServer);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.DNS_IPV4_NAME_SERVER, nameServer);
        return false;
    }
}
