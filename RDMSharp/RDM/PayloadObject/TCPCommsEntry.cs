using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RDMSharp.PayloadObject;

/// <summary>
/// One entry of TCP_COMMS_STATUS (E1.33 section 7.6.3): the TCP connection of a Component to the Broker of one Scope. 87 octets: a
/// fixed 63 octet Scope string, the IPv4 and the IPv6 address of the Broker (all zero when there is no connection of that kind), its port
/// (0 without a connection) and the count of unhealthy TCP events. A GET response carries one entry per Scope.
/// </summary>
[DataTreeObject(ERDM_Parameter.TCP_COMMS_STATUS, Command.ECommandDublicate.GetResponse, true, "entries")]
public class TCPCommsEntry : AbstractRDMPayloadObject
{
    private static readonly IPv4Address noIPv4 = new IPv4Address(new byte[4]);

    [DataTreeObjectConstructor]
    public TCPCommsEntry(
        [DataTreeObjectParameter("scope")] string scopeString,
        [DataTreeObjectParameter("broker_ipv4_address")] IPv4Address brokerIPv4,
        [DataTreeObjectParameter("broker_ipv6_address")] IPv6Address brokerIPv6,
        [DataTreeObjectParameter("broker_port")] ushort brokerPort,
        [DataTreeObjectParameter("unhealthy_tcp_events")] ushort unhealthyTCPEvents)
    {
        scopeString ??= string.Empty;
        if (scopeString.Length > 62)
            scopeString = scopeString.Substring(0, 62);

        this.ScopeString = scopeString;
        this.BrokerIPv4 = brokerIPv4;
        this.BrokerIPv6 = brokerIPv6;
        this.BrokerPort = brokerPort;
        this.UnhealthyTCPEvents = unhealthyTCPEvents;
    }

    /// <param name="brokerAddress">The Broker connected to, IPv4 or IPv6; <c>null</c> without a connection.</param>
    public TCPCommsEntry(
        string scopeString = default,
        IPAddress brokerAddress = default,
        ushort brokerPort = default,
        ushort unhealthyTCPEvents = default) : this(
            scopeString,
            brokerAddress?.AddressFamily == AddressFamily.InterNetwork ? brokerAddress : noIPv4,
            brokerAddress?.AddressFamily == AddressFamily.InterNetworkV6 ? brokerAddress : IPv6Address.Empty,
            brokerPort,
            unhealthyTCPEvents)
    {
    }

    [DataTreeObjectProperty("scope", 0)]
    public string ScopeString { get; private set; }
    /// <summary>0.0.0.0 without an IPv4 connection.</summary>
    [DataTreeObjectProperty("broker_ipv4_address", 1)]
    public IPv4Address BrokerIPv4 { get; private set; }
    /// <summary>:: without an IPv6 connection.</summary>
    [DataTreeObjectProperty("broker_ipv6_address", 2)]
    public IPv6Address BrokerIPv6 { get; private set; }
    /// <summary>0 without a connection.</summary>
    [DataTreeObjectProperty("broker_port", 3)]
    public ushort BrokerPort { get; private set; }
    [DataTreeObjectProperty("unhealthy_tcp_events", 4)]
    public ushort UnhealthyTCPEvents { get; private set; }

    /// <summary>The Broker connected to (IPv4 before IPv6); <c>null</c> without a connection.</summary>
    public IPAddress BrokerAddress
    {
        get
        {
            if (((byte[])BrokerIPv4).Any(b => b != 0))
                return BrokerIPv4;
            if (((byte[])BrokerIPv6).Any(b => b != 0))
                return BrokerIPv6;
            return null;
        }
    }

    /// <summary>The Component is connected to a Broker of the Scope.</summary>
    public bool IsConnected => BrokerAddress is not null && BrokerPort != 0;

    public const int PDL = 0x57;

    public override string ToString()
    {
        StringBuilder b = new StringBuilder();
        b.AppendLine("TCPCommsEntry");
        b.AppendLine($"ScopeString:        {ScopeString}");
        b.AppendLine($"BrokerAddress:      {BrokerAddress}");
        b.AppendLine($"BrokerPort:         {BrokerPort}");
        b.AppendLine($"UnhealthyTCPEvents: {UnhealthyTCPEvents}");

        return b.ToString();
    }

    public static TCPCommsEntry FromMessage(RDMMessage msg)
    {
        RDMMessageInvalidException.ThrowIfInvalidPDL(msg, ERDM_Command.GET_COMMAND_RESPONSE, ERDM_Parameter.TCP_COMMS_STATUS, PDL);

        return FromPayloadData(msg.ParameterData);
    }
    public static TCPCommsEntry FromPayloadData(byte[] data)
    {
        RDMMessageInvalidPDLException.ThrowIfInvalidPDL(data, PDL);
        var scopeString = Tools.DataToString(ref data, 63).Replace("\u0000", "");
        var brokerIPv4 = Tools.DataToIPAddressIPv4(ref data);
        IPv6Address brokerIPv6 = Tools.DataToIPAddressIPv6(ref data);
        ushort brokerPort = Tools.DataToUShort(ref data);
        ushort unhealthyTCPEvents = Tools.DataToUShort(ref data);
        return new TCPCommsEntry(scopeString, brokerIPv4, brokerIPv6, brokerPort, unhealthyTCPEvents);
    }
    public override byte[] ToPayloadData()
    {
        List<byte> scopeStringBytes = new List<byte>();
        scopeStringBytes.AddRange(Tools.ValueToData(this.ScopeString, 62));
        while (scopeStringBytes.Count < 63)
            scopeStringBytes.Add(0);

        List<byte> data = new List<byte>();
        data.AddRange(scopeStringBytes);
        data.AddRange((byte[])this.BrokerIPv4);
        data.AddRange((byte[])this.BrokerIPv6);
        data.AddRange(Tools.ValueToData(this.BrokerPort));
        data.AddRange(Tools.ValueToData(this.UnhealthyTCPEvents));
        return data.ToArray();
    }
}
