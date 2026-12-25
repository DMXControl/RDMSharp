using Microsoft.Extensions.Logging;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The network interfaces of E1.37-2: LIST_INTERFACES, INTERFACE_LABEL, INTERFACE_HARDWARE_ADDRESS_TYPE, IPV4_DHCP_MODE,
/// IPV4_ZEROCONF_MODE, IPV4_CURRENT_ADDRESS, IPV4_STATIC_ADDRESS, INTERFACE_RENEW_DHCP, INTERFACE_RELEASE_DHCP and
/// INTERFACE_APPLY_CONFIGURATION.
/// <list type="bullet">
/// <item>A SET of IPV4_DHCP_MODE, IPV4_ZEROCONF_MODE or IPV4_STATIC_ADDRESS is the configuration: GET answers it at once, the interface
/// takes it with INTERFACE_APPLY_CONFIGURATION of that interface (4.4, 4.5, 4.7, 4.8).</item>
/// <item>An Interface Identifier that is not listed is answered with NR_DATA_OUT_OF_RANGE, DHCP or Zeroconf on an interface without it
/// with NR_ACTION_NOT_SUPPORTED, a failure of the interface with NR_HARDWARE_FAULT.</item>
/// </list>
/// </summary>
public sealed class InterfaceModule : AbstractParameterIDModule
{
    private const string _moduleName = "Interface";
    private const string _moduleDisplayName = "Interface";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.LIST_INTERFACES,
        ERDM_Parameter.INTERFACE_LABEL,
        ERDM_Parameter.INTERFACE_HARDWARE_ADDRESS_TYPE,
        ERDM_Parameter.IPV4_DHCP_MODE,
        ERDM_Parameter.IPV4_ZEROCONF_MODE,
        ERDM_Parameter.IPV4_CURRENT_ADDRESS,
        ERDM_Parameter.IPV4_STATIC_ADDRESS,
        ERDM_Parameter.INTERFACE_RENEW_DHCP,
        ERDM_Parameter.INTERFACE_RELEASE_DHCP,
        ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION
    };

    public override string DisplayName => _moduleDisplayName;

    private readonly ConcurrentDictionary<uint, Interface> _interfaces = new ConcurrentDictionary<uint, Interface>();
    public IReadOnlyCollection<Interface> Interfaces
    {
        get
        {
            return _interfaces.Values.ToList();
        }
    }
    private ConcurrentDictionary<object, object> lableDict = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> hardwareAddressDict = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> currentAddressDict = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> staticAddressDict = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> dhcpModeDict = new ConcurrentDictionary<object, object>();
    private ConcurrentDictionary<object, object> zeroConfModeDict = new ConcurrentDictionary<object, object>();

    /// <summary>What a controller set and the interface did not take yet (generated device).</summary>
    private sealed class PendingConfiguration
    {
        public bool? DHCP;
        public bool? ZeroConf;
        public (IPv4Address Address, byte Netmask)? Static;
    }
    private readonly Dictionary<uint, PendingConfiguration> pendingConfigurations = new Dictionary<uint, PendingConfiguration>();
    private readonly object configurationLock = new object();

    public InterfaceModule(IReadOnlyCollection<Interface> interfaces) : base(
        _moduleName,
        _moduleParameters)
    {
        foreach (var _interface in interfaces)
            _interfaces.TryAdd(_interface.InterfaceId, _interface);
    }
    public InterfaceModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
        fillFromRemoteCache();
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        foreach (var iface in _interfaces.Values)
        {
            lableDict.TryAdd(iface.InterfaceId, new GetInterfaceNameResponse(iface.InterfaceId, iface.Lable));
            hardwareAddressDict.TryAdd(iface.InterfaceId, new GetHardwareAddressResponse(iface.InterfaceId, iface.MACAddress));
            currentAddressDict.TryAdd(iface.InterfaceId, new GetIPv4CurrentAddressResponse(iface.InterfaceId, iface.CurrentIP, iface.CurrentSubnetMask, iface.CurrentIP_DHCPStatus));
            staticAddressDict.TryAdd(iface.InterfaceId, new GetSetIPv4StaticAddress(iface.InterfaceId, iface.StaticIP, iface.StaticSubnetMask));
            dhcpModeDict.TryAdd(iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, iface.SupportsDHCP && iface.DHCP));
            zeroConfModeDict.TryAdd(iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, iface.SupportsZeroConf && iface.ZeroConf));
            iface.PropertyChanged += Iface_PropertyChanged;
        }

        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.INTERFACE_LABEL, lableDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.INTERFACE_HARDWARE_ADDRESS_TYPE, hardwareAddressDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.IPV4_CURRENT_ADDRESS, currentAddressDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.IPV4_STATIC_ADDRESS, staticAddressDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.IPV4_DHCP_MODE, dhcpModeDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.IPV4_ZEROCONF_MODE, zeroConfModeDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LIST_INTERFACES, _interfaces.Values.Select(i => new InterfaceDescriptor(i.InterfaceId, i.HardwareType)).ToArray());
    }

    protected override void OnDispose()
    {
        if (ParentGeneratedDevice is null)
            return;
        foreach (var iface in _interfaces.Values)
            iface.PropertyChanged -= Iface_PropertyChanged;
    }

    private ConcurrentDictionary<object, object> cachedDictionary(ERDM_Parameter parameter, ConcurrentDictionary<object, object> current)
    {
        if (ParentRemoteDevice.TryGetParameterValue(parameter, out object value) && value is ConcurrentDictionary<object, object> dict)
            return dict;
        return current;
    }

    private void fillFromRemoteCache()
    {
        if (!ParentRemoteDevice.TryGetParameterValue(ERDM_Parameter.LIST_INTERFACES, out object value) || value is not InterfaceDescriptor[] interfaceDescriptors)
            return;

        lableDict = cachedDictionary(ERDM_Parameter.INTERFACE_LABEL, lableDict);
        hardwareAddressDict = cachedDictionary(ERDM_Parameter.INTERFACE_HARDWARE_ADDRESS_TYPE, hardwareAddressDict);
        currentAddressDict = cachedDictionary(ERDM_Parameter.IPV4_CURRENT_ADDRESS, currentAddressDict);
        staticAddressDict = cachedDictionary(ERDM_Parameter.IPV4_STATIC_ADDRESS, staticAddressDict);
        dhcpModeDict = cachedDictionary(ERDM_Parameter.IPV4_DHCP_MODE, dhcpModeDict);
        zeroConfModeDict = cachedDictionary(ERDM_Parameter.IPV4_ZEROCONF_MODE, zeroConfModeDict);

        // an interface the device does not list any more (another configuration, new firmware) is gone
        var listed = interfaceDescriptors.Select(d => d.InterfaceId).ToHashSet();
        foreach (uint gone in _interfaces.Keys.Where(id => !listed.Contains(id)).ToArray())
            _interfaces.TryRemove(gone, out _);

        foreach (InterfaceDescriptor interfaceDescriptor in interfaceDescriptors)
        {
            uint interfaceId = interfaceDescriptor.InterfaceId;
            var _interface = _interfaces.GetOrAdd(interfaceId, id => new Interface(id, interfaceDescriptor.HardwareType) { MirrorsRemoteDevice = true });

            if (lableDict.TryGetValue(interfaceId, out object lableValue) && lableValue is GetInterfaceNameResponse getInterfaceNameResponse)
                _interface.Lable = getInterfaceNameResponse.Label;

            if (hardwareAddressDict.TryGetValue(interfaceId, out object hardwareAddressValue) && hardwareAddressValue is GetHardwareAddressResponse getHardwareAddressResponse)
                _interface.MACAddress = getHardwareAddressResponse.HardwareAddress;

            if (currentAddressDict.TryGetValue(interfaceId, out object currentAddressValue) && currentAddressValue is GetIPv4CurrentAddressResponse getIPv4CurrentAddressResponse)
            {
                _interface.CurrentIP = getIPv4CurrentAddressResponse.IPAddress;
                _interface.CurrentSubnetMask = getIPv4CurrentAddressResponse.Netmask;
                _interface.CurrentIP_DHCPStatus = getIPv4CurrentAddressResponse.DHCPStatus;
            }

            if (staticAddressDict.TryGetValue(interfaceId, out object staticAddressValue) && staticAddressValue is GetSetIPv4StaticAddress getSetIPv4StaticAddress)
            {
                _interface.StaticIP = getSetIPv4StaticAddress.IPAddress;
                _interface.StaticSubnetMask = getSetIPv4StaticAddress.Netmask;
            }

            if (dhcpModeDict.TryGetValue(interfaceId, out object dhcpModeValue) && dhcpModeValue is GetSetIPV4_xxx_Mode getSetIPV4_DHCP_Mode)
                _interface.DHCP = getSetIPV4_DHCP_Mode.Enabled;

            if (zeroConfModeDict.TryGetValue(interfaceId, out object zeroConfModeValue) && zeroConfModeValue is GetSetIPV4_xxx_Mode getSetIPV4_ZeroConf_Mode)
                _interface.ZeroConf = getSetIPV4_ZeroConf_Mode.Enabled;
        }
    }

    private bool isPending(uint interfaceId, Func<PendingConfiguration, bool> what)
    {
        lock (configurationLock)
            return pendingConfigurations.TryGetValue(interfaceId, out var pending) && what(pending);
    }

    private void Iface_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not Interface iface || this.ParentGeneratedDevice is null)
            return;

        // a configuration a controller set and did not apply yet stays what GET answers (E1.37-2 4.4, 4.5, 4.7)
        switch (e.PropertyName)
        {
            case (nameof(Interface.DHCP)):
                if (!isPending(iface.InterfaceId, p => p.DHCP.HasValue))
                    publish(ERDM_Parameter.IPV4_DHCP_MODE, dhcpModeDict, iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, iface.SupportsDHCP && iface.DHCP));
                break;
            case (nameof(Interface.ZeroConf)):
                if (!isPending(iface.InterfaceId, p => p.ZeroConf.HasValue))
                    publish(ERDM_Parameter.IPV4_ZEROCONF_MODE, zeroConfModeDict, iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, iface.SupportsZeroConf && iface.ZeroConf));
                break;

            case (nameof(Interface.StaticIP)):
            case (nameof(Interface.StaticSubnetMask)):
                if (!isPending(iface.InterfaceId, p => p.Static.HasValue))
                    publish(ERDM_Parameter.IPV4_STATIC_ADDRESS, staticAddressDict, iface.InterfaceId, new GetSetIPv4StaticAddress(iface.InterfaceId, iface.StaticIP, iface.StaticSubnetMask));
                break;
            case (nameof(Interface.CurrentIP)):
            case (nameof(Interface.CurrentSubnetMask)):
            case (nameof(Interface.CurrentIP_DHCPStatus)):
                publish(ERDM_Parameter.IPV4_CURRENT_ADDRESS, currentAddressDict, iface.InterfaceId, new GetIPv4CurrentAddressResponse(iface.InterfaceId, iface.CurrentIP, iface.CurrentSubnetMask, iface.CurrentIP_DHCPStatus));
                break;
        }
    }

    private void publish(ERDM_Parameter parameter, ConcurrentDictionary<object, object> dict, uint interfaceId, object value)
    {
        dict.AddOrUpdate(interfaceId, (_) => value, (_, _) => value);
        this.ParentGeneratedDevice?.setParameterValue(parameter, dict, interfaceId);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        Interface iface = null;
        if (index is uint ui)
            _interfaces.TryGetValue(ui, out iface);

        if (newValue is ConcurrentDictionary<object, object> dict && index is not null)
            newValue = dict.GetValueOrDefault(index);

        switch (parameter)
        {
            case ERDM_Parameter.LIST_INTERFACES:
                if (ParentRemoteDevice is not null)
                    fillFromRemoteCache();
                OnPropertyChanged(nameof(Interfaces));
                break;
        }

        // the values of a generated device are the ones of its interfaces, a remote device is mirrored
        if (ParentRemoteDevice is null || iface is null)
            return;

        switch (parameter)
        {
            case ERDM_Parameter.INTERFACE_LABEL when newValue is GetInterfaceNameResponse label:
                iface.Lable = label.Label;
                break;
            case ERDM_Parameter.INTERFACE_HARDWARE_ADDRESS_TYPE when newValue is GetHardwareAddressResponse hardwareAddress:
                iface.MACAddress = hardwareAddress.HardwareAddress;
                break;
            case ERDM_Parameter.IPV4_CURRENT_ADDRESS when newValue is GetIPv4CurrentAddressResponse current:
                iface.CurrentIP = current.IPAddress;
                iface.CurrentSubnetMask = current.Netmask;
                iface.CurrentIP_DHCPStatus = current.DHCPStatus;
                break;
            case ERDM_Parameter.IPV4_STATIC_ADDRESS when newValue is GetSetIPv4StaticAddress staticAddress:
                iface.StaticIP = staticAddress.IPAddress;
                iface.StaticSubnetMask = staticAddress.Netmask;
                break;
            case ERDM_Parameter.IPV4_DHCP_MODE when newValue is GetSetIPV4_xxx_Mode dhcpMode:
                iface.DHCP = dhcpMode.Enabled;
                break;
            case ERDM_Parameter.IPV4_ZEROCONF_MODE when newValue is GetSetIPV4_xxx_Mode zeroConfMode:
                iface.ZeroConf = zeroConfMode.Enabled;
                break;
        }
    }

    #region Generated device (responder)
    private PendingConfiguration pendingOf(uint interfaceId)
    {
        if (!pendingConfigurations.TryGetValue(interfaceId, out var pending))
            pendingConfigurations[interfaceId] = pending = new PendingConfiguration();
        return pending;
    }

    private void configureDHCP(Interface iface, bool enabled)
    {
        lock (configurationLock)
        {
            pendingOf(iface.InterfaceId).DHCP = enabled;
            publish(ERDM_Parameter.IPV4_DHCP_MODE, dhcpModeDict, iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, enabled));
        }
    }
    private void configureZeroConf(Interface iface, bool enabled)
    {
        lock (configurationLock)
        {
            pendingOf(iface.InterfaceId).ZeroConf = enabled;
            publish(ERDM_Parameter.IPV4_ZEROCONF_MODE, zeroConfModeDict, iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, enabled));
        }
    }
    private void configureStaticAddress(Interface iface, IPv4Address address, byte netmask)
    {
        lock (configurationLock)
        {
            pendingOf(iface.InterfaceId).Static = (address, netmask);
            publish(ERDM_Parameter.IPV4_STATIC_ADDRESS, staticAddressDict, iface.InterfaceId, new GetSetIPv4StaticAddress(iface.InterfaceId, address, netmask));
        }
    }

    /// <summary>
    /// The interface takes the configuration set so far (E1.37-2 4.8). If it fails the exception is passed on and the configuration stays
    /// pending.
    /// </summary>
    private void applyConfiguration(Interface iface)
    {
        lock (configurationLock)
        {
            if (!pendingConfigurations.TryGetValue(iface.InterfaceId, out var pending))
                return;
            iface.ApplyConfiguration(
                pending.DHCP ?? iface.DHCP,
                pending.ZeroConf ?? iface.ZeroConf,
                pending.Static?.Address ?? iface.StaticIP,
                pending.Static?.Netmask ?? iface.StaticSubnetMask);
            pendingConfigurations.Remove(iface.InterfaceId);

            // from now on GET answers what the interface took
            publish(ERDM_Parameter.IPV4_DHCP_MODE, dhcpModeDict, iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, iface.SupportsDHCP && iface.DHCP));
            publish(ERDM_Parameter.IPV4_ZEROCONF_MODE, zeroConfModeDict, iface.InterfaceId, new GetSetIPV4_xxx_Mode(iface.InterfaceId, iface.SupportsZeroConf && iface.ZeroConf));
            publish(ERDM_Parameter.IPV4_STATIC_ADDRESS, staticAddressDict, iface.InterfaceId, new GetSetIPv4StaticAddress(iface.InterfaceId, iface.StaticIP, iface.StaticSubnetMask));
        }
    }

    /// <summary>E1.37-2 4.9: a static address or DHCP disabled is NR_ACTION_NOT_SUPPORTED.</summary>
    private static bool canRenewDHCP(Interface iface) => iface.SupportsDHCP && iface.DHCP && iface.StaticIP == IPv4Address.Empty;

    /// <summary>E1.37-2 4.10: only an address given by DHCP (no static address, DHCP enabled) can be released.</summary>
    private static bool canReleaseDHCP(Interface iface) => iface.SupportsDHCP && iface.CurrentIP_DHCPStatus == ERDM_DHCPStatusMode.ACTIVE;

    /// <summary>The value of the Parameter Data, <c>null</c> if the parser can not read it.</summary>
    private static object valueOf(RDMMessage message)
    {
        try
        {
            return message.Value;
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, $"{message.Parameter} of {message.SourceUID} can not be read");
            return null;
        }
    }

    /// <summary>
    /// The Parameter Data the parser does not take: of the length the define has it holds a value out of range (e.g. a netmask above 32 or
    /// the Interface Identifier 0), that is NR_DATA_OUT_OF_RANGE; another length is NR_FORMAT_ERROR.
    /// </summary>
    private static RDMMessage unreadable(RDMMessage message)
    {
        int length = message.Parameter switch
        {
            ERDM_Parameter.IPV4_DHCP_MODE or ERDM_Parameter.IPV4_ZEROCONF_MODE => 5,
            ERDM_Parameter.IPV4_STATIC_ADDRESS => GetSetIPv4StaticAddress.PDL,
            _ => 4,
        };
        return response(message, message.PDL == length ? ERDM_NackReason.DATA_OUT_OF_RANGE : ERDM_NackReason.FORMAT_ERROR);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.SourceUID = request.DestUID;
        message.DestUID = request.SourceUID;
        message.Parameter = request.Parameter;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        return message;
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        object value = valueOf(message);
        uint interfaceId;
        switch (value)
        {
            case GetSetIPV4_xxx_Mode mode when message.Parameter is ERDM_Parameter.IPV4_DHCP_MODE or ERDM_Parameter.IPV4_ZEROCONF_MODE:
                interfaceId = mode.InterfaceId;
                break;
            case GetSetIPv4StaticAddress staticAddress when message.Parameter is ERDM_Parameter.IPV4_STATIC_ADDRESS:
                interfaceId = staticAddress.InterfaceId;
                break;
            case uint id when message.Parameter is ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION or ERDM_Parameter.INTERFACE_RENEW_DHCP or ERDM_Parameter.INTERFACE_RELEASE_DHCP:
                interfaceId = id;
                break;
            default:
                return unreadable(message);
        }

        // E1.37-2 4.4 - 4.10: an interface that would not be listed in LIST_INTERFACES
        if (!_interfaces.TryGetValue(interfaceId, out Interface iface))
            return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);

        try
        {
            switch (message.Parameter)
            {
                case ERDM_Parameter.IPV4_DHCP_MODE:
                    if (!iface.SupportsDHCP)
                        return response(message, ERDM_NackReason.ACTION_NOT_SUPPORTED);
                    configureDHCP(iface, ((GetSetIPV4_xxx_Mode)value).Enabled);
                    break;
                case ERDM_Parameter.IPV4_ZEROCONF_MODE:
                    if (!iface.SupportsZeroConf)
                        return response(message, ERDM_NackReason.ACTION_NOT_SUPPORTED);
                    configureZeroConf(iface, ((GetSetIPV4_xxx_Mode)value).Enabled);
                    break;
                case ERDM_Parameter.IPV4_STATIC_ADDRESS:
                    var staticAddress = (GetSetIPv4StaticAddress)value;
                    configureStaticAddress(iface, staticAddress.IPAddress, staticAddress.Netmask);
                    break;
                case ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION:
                    applyConfiguration(iface);
                    break;
                case ERDM_Parameter.INTERFACE_RENEW_DHCP:
                    if (!canRenewDHCP(iface))
                        return response(message, ERDM_NackReason.ACTION_NOT_SUPPORTED);
                    iface.RenewDHCP();
                    break;
                case ERDM_Parameter.INTERFACE_RELEASE_DHCP:
                    if (!canReleaseDHCP(iface))
                        return response(message, ERDM_NackReason.ACTION_NOT_SUPPORTED);
                    iface.ReleaseDHCP();
                    break;
            }
        }
        catch (Exception ex)
        {
            // the interface did not do it: that is not acknowledged
            Logger?.LogError(ex, $"Interface {interfaceId} failed on {message.Parameter}");
            return response(message, ERDM_NackReason.HARDWARE_FAULT);
        }
        return response(message);
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        switch (parameter)
        {
            case ERDM_Parameter.IPV4_DHCP_MODE when command is ERDM_Command.SET_COMMAND:
            case ERDM_Parameter.IPV4_ZEROCONF_MODE when command is ERDM_Command.SET_COMMAND:
            case ERDM_Parameter.IPV4_STATIC_ADDRESS when command is ERDM_Command.SET_COMMAND:
            case ERDM_Parameter.INTERFACE_RENEW_DHCP when command is ERDM_Command.SET_COMMAND:
            case ERDM_Parameter.INTERFACE_RELEASE_DHCP when command is ERDM_Command.SET_COMMAND:
            case ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION when command is ERDM_Command.SET_COMMAND:
                return true;
        }
        return base.IsHandlingParameter(parameter, command);
    }
    #endregion

    #region Both sides
    /// <summary>
    /// Sets the DHCP mode of an interface (SET IPV4_DHCP_MODE). It takes effect with <see cref="ApplyConfiguration"/>.
    /// </summary>
    /// <returns><c>true</c> if the device took it</returns>
    public async Task<bool> SetDHCPMode(uint interfaceId, bool enabled)
    {
        if (ParentGeneratedDevice is not null)
        {
            if (!_interfaces.TryGetValue(interfaceId, out var iface) || !iface.SupportsDHCP)
                return false;
            configureDHCP(iface, enabled);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.IPV4_DHCP_MODE, new GetSetIPV4_xxx_Mode(interfaceId, enabled));
        return false;
    }

    /// <summary>
    /// Sets the Zeroconf mode of an interface (SET IPV4_ZEROCONF_MODE). It takes effect with <see cref="ApplyConfiguration"/>.
    /// </summary>
    /// <returns><c>true</c> if the device took it</returns>
    public async Task<bool> SetZeroConfMode(uint interfaceId, bool enabled)
    {
        if (ParentGeneratedDevice is not null)
        {
            if (!_interfaces.TryGetValue(interfaceId, out var iface) || !iface.SupportsZeroConf)
                return false;
            configureZeroConf(iface, enabled);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.IPV4_ZEROCONF_MODE, new GetSetIPV4_xxx_Mode(interfaceId, enabled));
        return false;
    }

    /// <summary>
    /// Sets the static address of an interface (SET IPV4_STATIC_ADDRESS), 0.0.0.0 for none. It takes effect with
    /// <see cref="ApplyConfiguration"/>.
    /// </summary>
    /// <returns><c>true</c> if the device took it</returns>
    public async Task<bool> SetStaticAddress(uint interfaceId, IPv4Address address, byte netmask)
    {
        if (netmask > 32)
            throw new ArgumentOutOfRangeException(nameof(netmask), "The netmask is 0 to 32");
        if (ParentGeneratedDevice is not null)
        {
            if (!_interfaces.TryGetValue(interfaceId, out var iface))
                return false;
            configureStaticAddress(iface, address, netmask);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.IPV4_STATIC_ADDRESS, new GetSetIPv4StaticAddress(interfaceId, address, netmask));
        return false;
    }

    /// <summary>The interface takes the configuration set before (SET INTERFACE_APPLY_CONFIGURATION).</summary>
    /// <returns><c>true</c> if the device did it</returns>
    public Task<bool> ApplyConfiguration(uint interfaceId)
        => doAction(ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, interfaceId, _ => true, applyConfiguration);

    /// <summary>The interface renews its DHCP lease (SET INTERFACE_RENEW_DHCP).</summary>
    /// <returns><c>true</c> if the device did it</returns>
    public Task<bool> RenewDHCP(uint interfaceId)
        => doAction(ERDM_Parameter.INTERFACE_RENEW_DHCP, interfaceId, canRenewDHCP, iface => iface.RenewDHCP());

    /// <summary>The interface releases its DHCP lease (SET INTERFACE_RELEASE_DHCP).</summary>
    /// <returns><c>true</c> if the device did it</returns>
    public Task<bool> ReleaseDHCP(uint interfaceId)
        => doAction(ERDM_Parameter.INTERFACE_RELEASE_DHCP, interfaceId, canReleaseDHCP, iface => iface.ReleaseDHCP());

    private async Task<bool> doAction(ERDM_Parameter parameter, uint interfaceId, Func<Interface, bool> allowed, Action<Interface> action)
    {
        if (ParentGeneratedDevice is not null)
        {
            if (!_interfaces.TryGetValue(interfaceId, out var iface) || !allowed(iface))
                return false;
            try
            {
                action(iface);
                return true;
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex, $"Interface {interfaceId} failed on {parameter}");
                return false;
            }
        }
        if (ParentRemoteDevice is not null)
        {
            bool done = await ParentRemoteDevice.SetParameter(parameter, interfaceId);
            // the addresses and modes may have changed: read them again soon
            if (done)
                ParentRemoteDevice.RefreshSoon(ERDM_Parameter.IPV4_CURRENT_ADDRESS, ERDM_Parameter.IPV4_DHCP_MODE, ERDM_Parameter.IPV4_ZEROCONF_MODE, ERDM_Parameter.IPV4_STATIC_ADDRESS);
            return done;
        }
        return false;
    }
    #endregion
}
