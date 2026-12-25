using RDMSharp.PayloadObject;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The TCP connections of a Component to its Brokers (E1.33 section 7.6.3, TCP_COMMS_STATUS): per Scope the Broker connected to and
/// the count of unhealthy TCP events. A SET with a Scope resets its count; a Scope the Component does not have is answered with
/// UNKNOWN_SCOPE.
/// </summary>
public sealed class TCPCommsStatusModule : AbstractParameterIDModule
{
    private const string _moduleName = "TCPCommsStatus";
    private const string _moduleDisplayName = "TCP Communication Status";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.TCP_COMMS_STATUS
    };

    public override string DisplayName => _moduleDisplayName;

    private readonly object sync = new object();
    private TCPCommsEntry[] _entries;

    /// <summary>One entry per Scope, empty until known.</summary>
    public IReadOnlyList<TCPCommsEntry> Entries
    {
        get
        {
            if (ParentDevice?.TryGetParameterValue(ERDM_Parameter.TCP_COMMS_STATUS, out object value) == true)
                return value switch
                {
                    TCPCommsEntry[] array => array,
                    TCPCommsEntry single => new[] { single },
                    IEnumerable<object> list => list.OfType<TCPCommsEntry>().ToArray(),
                    _ => Array.Empty<TCPCommsEntry>(),
                };
            return Array.Empty<TCPCommsEntry>();
        }
    }

    /// <param name="entries">The Scopes of the Component and their connections.</param>
    public TCPCommsStatusModule(params TCPCommsEntry[] entries) : base(
        _moduleName,
        _moduleParameters)
    {
        if (entries is null || entries.Length == 0)
            throw new ArgumentException("At least one Scope", nameof(entries));
        if (entries.Select(e => e.ScopeString).Distinct(StringComparer.Ordinal).Count() != entries.Length)
            throw new ArgumentException("Each Scope once", nameof(entries));
        _entries = entries;
    }
    public TCPCommsStatusModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        lock (sync)
            device.setParameterValue(ERDM_Parameter.TCP_COMMS_STATUS, _entries);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.TCP_COMMS_STATUS)
            OnPropertyChanged(nameof(Entries));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.TCP_COMMS_STATUS && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.TCP_COMMS_STATUS && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.Value is not string scope)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (!update(scope, e => new TCPCommsEntry(e.ScopeString, e.BrokerIPv4, e.BrokerIPv6, e.BrokerPort, 0)))
                return response(message, ERDM_NackReason.UNKNOWN_SCOPE);
            return response(message);
        }
        return base.handleRequest(message);
    }

    /// <summary>Changes the entry of <paramref name="scope"/> on a generated device; <c>false</c> if it has no such Scope.</summary>
    private bool update(string scope, Func<TCPCommsEntry, TCPCommsEntry> change)
    {
        lock (sync)
        {
            int i = Array.FindIndex(_entries ?? Array.Empty<TCPCommsEntry>(), e => string.Equals(e.ScopeString, scope, StringComparison.Ordinal));
            if (i < 0)
                return false;
            var entries = (TCPCommsEntry[])_entries.Clone();
            entries[i] = change(entries[i]);
            _entries = entries;
            ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.TCP_COMMS_STATUS, entries);
            return true;
        }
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

    /// <summary>A generated device connected to the Broker of <paramref name="scope"/>, or lost it (<paramref name="broker"/> <c>null</c>).</summary>
    public bool SetConnection(string scope, IPAddress broker, ushort port)
        => ParentGeneratedDevice is not null && update(scope, e => new TCPCommsEntry(e.ScopeString, broker, broker is null ? (ushort)0 : port, e.UnhealthyTCPEvents));

    /// <summary>A generated device counts an unhealthy TCP event at the connection of <paramref name="scope"/>.</summary>
    public bool CountUnhealthyEvent(string scope)
        => ParentGeneratedDevice is not null && update(scope, e => new TCPCommsEntry(e.ScopeString, e.BrokerIPv4, e.BrokerIPv6, e.BrokerPort,
            (ushort)Math.Min(ushort.MaxValue, e.UnhealthyTCPEvents + 1)));

    /// <summary>Resets the count of unhealthy TCP events of <paramref name="scope"/>.</summary>
    public async Task<bool> ResetUnhealthyEvents(string scope)
    {
        if (ParentGeneratedDevice is not null)
            return update(scope, e => new TCPCommsEntry(e.ScopeString, e.BrokerIPv4, e.BrokerIPv6, e.BrokerPort, 0));
        if (ParentRemoteDevice is not null)
        {
            if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.TCP_COMMS_STATUS, scope))
                return false;
            // the counts are only in the GET: read them again
            await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.TCP_COMMS_STATUS);
            return true;
        }
        return false;
    }
}
