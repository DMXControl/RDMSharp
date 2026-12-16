using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RDMSharp.PayloadObject;

/// <summary>
/// COMPONENT_SCOPE (E1.33 section 7.6.2): the Scope of a slot and the static Broker address. 88 octets: slot, a fixed 63 octet
/// Scope string, the static config type, the IPv4 and the IPv6 address (each one all zero unless it is the configured one) and the port.
/// </summary>
[DataTreeObject(ERDM_Parameter.COMPONENT_SCOPE, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.COMPONENT_SCOPE, Command.ECommandDublicate.SetRequest)]
public class GetSetComponentScope : AbstractRDMPayloadObject
{
    private static readonly IPv4Address noIPv4 = new IPv4Address(new byte[4]);

    [DataTreeObjectConstructor]
    public GetSetComponentScope(
        [DataTreeObjectParameter("scope_slot")] ushort scopeSlot,
        [DataTreeObjectParameter("scope")] string scopeString,
        [DataTreeObjectParameter("static_config_type")] byte staticConfigType,
        [DataTreeObjectParameter("static_broker_ipv4_address")] IPv4Address staticBrokerIPv4,
        [DataTreeObjectParameter("static_broker_ipv6_address")] IPv6Address staticBrokerIPv6,
        [DataTreeObjectParameter("static_broker_port")] ushort staticBrokerPort)
    {
        scopeString ??= string.Empty;
        if (scopeString.Length > 62)
            scopeString = scopeString.Substring(0, 62);

        this.ScopeSlot = scopeSlot;
        this.ScopeString = scopeString;
        this.StaticConfigType = (ERDM_StaticConfig)staticConfigType;
        this.StaticBrokerIPv4 = staticBrokerIPv4;
        this.StaticBrokerIPv6 = staticBrokerIPv6;
        this.StaticBrokerPort = staticBrokerPort;
    }

    public GetSetComponentScope(
        ushort scopeSlot = default,
        string scopeString = default,
        ERDM_StaticConfig staticConfigType = default,
        IPAddress staticBrokerIPv4 = default,
        IPAddress staticBrokerIPv6 = default,
        ushort staticBrokerPort = default) : this(
            scopeSlot,
            scopeString,
            (byte)staticConfigType,
            staticConfigType == ERDM_StaticConfig.IPv4 && staticBrokerIPv4 != null ? checkFamily(staticBrokerIPv4, AddressFamily.InterNetwork, nameof(staticBrokerIPv4)) : noIPv4,
            staticConfigType == ERDM_StaticConfig.IPv6 && staticBrokerIPv6 != null ? checkFamily(staticBrokerIPv6, AddressFamily.InterNetworkV6, nameof(staticBrokerIPv6)) : IPv6Address.Empty,
            staticBrokerPort)
    {
    }

    public GetSetComponentScope(
        ushort scopeSlot = default,
        string scopeString = default,
        IPAddress staticBroker = default,
        ushort staticBrokerPort = default) : this(
            scopeSlot: scopeSlot,
            scopeString: scopeString,
            staticConfigType: getStaticConfig(staticBroker),
            staticBrokerIPv4: staticBroker?.AddressFamily == AddressFamily.InterNetwork ? staticBroker : null,
            staticBrokerIPv6: staticBroker?.AddressFamily == AddressFamily.InterNetworkV6 ? staticBroker : null,
            staticBrokerPort: staticBrokerPort)
    {
    }

    private static IPAddress checkFamily(IPAddress address, AddressFamily family, string name)
    {
        if (address.AddressFamily != family)
            throw new ArgumentException(family == AddressFamily.InterNetwork ? $"{name} should be IPv4 ;)" : $"{name} should be IPv6 ;)");
        return address;
    }

    private static ERDM_StaticConfig getStaticConfig(IPAddress ipaddress)
    {
        switch (ipaddress?.AddressFamily)
        {
            case AddressFamily.InterNetwork:
                return ERDM_StaticConfig.IPv4;
            case AddressFamily.InterNetworkV6:
                return ERDM_StaticConfig.IPv6;
        }
        return ERDM_StaticConfig.NO;
    }

    [DataTreeObjectProperty("scope_slot", 0)]
    public ushort ScopeSlot { get; private set; }
    [DataTreeObjectProperty("scope", 1)]
    public string ScopeString { get; private set; }
    [DataTreeObjectProperty("static_config_type", 2)]
    public ERDM_StaticConfig StaticConfigType { get; private set; }
    /// <summary>0.0.0.0 unless <see cref="StaticConfigType"/> is IPv4.</summary>
    [DataTreeObjectProperty("static_broker_ipv4_address", 3)]
    public IPv4Address StaticBrokerIPv4 { get; private set; }
    /// <summary>:: unless <see cref="StaticConfigType"/> is IPv6.</summary>
    [DataTreeObjectProperty("static_broker_ipv6_address", 4)]
    public IPv6Address StaticBrokerIPv6 { get; private set; }
    [DataTreeObjectProperty("static_broker_port", 5)]
    public ushort StaticBrokerPort { get; private set; }

    /// <summary>The configured static Broker address; <c>null</c> without a static configuration.</summary>
    public IPAddress StaticBroker => StaticConfigType switch
    {
        ERDM_StaticConfig.IPv4 => StaticBrokerIPv4,
        ERDM_StaticConfig.IPv6 => StaticBrokerIPv6,
        _ => null,
    };

    public const int PDL = 0x58;

    public override string ToString()
    {
        StringBuilder b = new StringBuilder();
        b.AppendLine("GetSetComponentScope");
        b.AppendLine($"ScopeSlot:        {ScopeSlot}");
        b.AppendLine($"ScopeString:      {ScopeString}");
        b.AppendLine($"StaticConfigType: {StaticConfigType}");
        b.AppendLine($"StaticBrokerIPv4: {StaticBrokerIPv4}");
        b.AppendLine($"StaticBrokerIPv6: {(IPAddress)StaticBrokerIPv6}");
        b.AppendLine($"StaticBrokerPort: {StaticBrokerPort}");

        return b.ToString();
    }

    public static GetSetComponentScope FromMessage(RDMMessage msg)
    {
        RDMMessageInvalidException.ThrowIfInvalidPDL(msg, ERDM_Command.GET_COMMAND_RESPONSE, ERDM_Parameter.COMPONENT_SCOPE, PDL);

        return FromPayloadData(msg.ParameterData);
    }
    public static GetSetComponentScope FromPayloadData(byte[] data)
    {
        RDMMessageInvalidPDLException.ThrowIfInvalidPDL(data, PDL);
        var scopeSlot = Tools.DataToUShort(ref data);
        var scopeString = Tools.DataToString(ref data, 63).Replace("\u0000", "");
        var staticConfigType = Tools.DataToByte(ref data);
        var staticBrokerIPv4 = Tools.DataToIPAddressIPv4(ref data);
        IPv6Address staticBrokerIPv6 = Tools.DataToIPAddressIPv6(ref data);
        ushort staticBrokerPort = Tools.DataToUShort(ref data);
        return new GetSetComponentScope(scopeSlot, scopeString, staticConfigType, staticBrokerIPv4, staticBrokerIPv6, staticBrokerPort);
    }
    public override byte[] ToPayloadData()
    {
        List<byte> scopeStringBytes = new List<byte>();
        scopeStringBytes.AddRange(Tools.ValueToData(this.ScopeString, 62));
        while (scopeStringBytes.Count < 63)
            scopeStringBytes.Add(0);

        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(this.ScopeSlot));
        data.AddRange(scopeStringBytes);
        data.AddRange(Tools.ValueToData(this.StaticConfigType));
        data.AddRange((byte[])this.StaticBrokerIPv4);
        data.AddRange((byte[])this.StaticBrokerIPv6);
        data.AddRange(Tools.ValueToData(this.StaticBrokerPort));
        return data.ToArray();
    }
}
