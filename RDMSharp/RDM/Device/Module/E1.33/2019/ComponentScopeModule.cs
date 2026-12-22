using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The RDMnet Scopes of a Component (E1.33 section 7.6.2, COMPONENT_SCOPE): per Scope slot the Scope and the static Broker it connects
/// to, or none when it looks for the Broker over DNS-SD.
/// <list type="bullet">
/// <item>Devices and Brokers have one slot (1); a slot that does not exist is answered with DATA_OUT_OF_RANGE.</item>
/// <item>A Scope is 1 to 62 octets of UTF-8. In a SET an empty Scope removes the Scope of the slot.</item>
/// </list>
/// </summary>
public sealed class ComponentScopeModule : AbstractParameterIDModule
{
    private const string _moduleName = "ComponentScope";
    private const string _moduleDisplayName = "Component Scope";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.COMPONENT_SCOPE
    };

    /// <summary>A Scope has at most 62 octets of UTF-8.</summary>
    public const int MaxScopeBytes = 62;
    /// <summary>The Scope of E1.33 when none is configured.</summary>
    public const string DefaultScope = "default";

    public override string DisplayName => _moduleDisplayName;

    private readonly GetSetComponentScope[] _initialScopes;
    private readonly ConcurrentDictionary<object, object> scopeDict = new ConcurrentDictionary<object, object>();

    /// <summary>The Scopes known so far by their slot.</summary>
    public IReadOnlyDictionary<ushort, GetSetComponentScope> Scopes
    {
        get
        {
            var result = new SortedDictionary<ushort, GetSetComponentScope>();
            if (ParentDevice?.TryGetParameterValue(ERDM_Parameter.COMPONENT_SCOPE, out object value) == true)
            {
                if (value is ConcurrentDictionary<object, object> dict)
                {
                    foreach (var scope in dict.Values.OfType<GetSetComponentScope>())
                        result[scope.ScopeSlot] = scope;
                }
                else if (value is GetSetComponentScope single)
                    result[single.ScopeSlot] = single;
            }
            return result;
        }
    }

    /// <summary>The Scope of the first slot, <c>null</c> until known.</summary>
    public GetSetComponentScope FirstScope => Scopes.Values.FirstOrDefault();

    /// <param name="scopes">The slots and their Scopes, slot 1 with the default Scope (no static Broker) if none are given.</param>
    public ComponentScopeModule(params GetSetComponentScope[] scopes) : base(
        _moduleName,
        _moduleParameters)
    {
        if (scopes is null || scopes.Length == 0)
            scopes = new[] { new GetSetComponentScope(1, DefaultScope, staticBroker: null, staticBrokerPort: 0) };
        foreach (var scope in scopes)
        {
            if (scope.ScopeSlot == 0)
                throw new ArgumentOutOfRangeException(nameof(scopes), "Scope slots start at 1");
            if (!IsValidScope(scope.ScopeString))
                throw new ArgumentOutOfRangeException(nameof(scopes), $"\"{scope.ScopeString}\" is no valid Scope");
        }
        if (scopes.Select(s => s.ScopeSlot).Distinct().Count() != scopes.Length)
            throw new ArgumentException("Each Scope slot once", nameof(scopes));
        _initialScopes = scopes;
    }
    public ComponentScopeModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    /// <summary>1 to 62 octets of UTF-8.</summary>
    public static bool IsValidScope(string scope) => !string.IsNullOrEmpty(scope) && Encoding.UTF8.GetByteCount(scope) <= MaxScopeBytes;

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        foreach (var scope in _initialScopes)
            scopeDict[scope.ScopeSlot] = scope;
        device.setParameterValue(ERDM_Parameter.COMPONENT_SCOPE, scopeDict);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.COMPONENT_SCOPE)
        {
            OnPropertyChanged(nameof(Scopes));
            OnPropertyChanged(nameof(FirstScope));
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.COMPONENT_SCOPE && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.COMPONENT_SCOPE && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.Value is not GetSetComponentScope scope)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (!scopeDict.ContainsKey(scope.ScopeSlot))
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            if (Encoding.UTF8.GetByteCount(scope.ScopeString ?? string.Empty) > MaxScopeBytes)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            // E1.33 7.6.2: a Static Config Type other than NO_STATIC_CONFIG, STATIC_CONFIG_IPV4 or STATIC_CONFIG_IPV6
            if (!Enum.IsDefined(typeof(ERDM_StaticConfig), scope.StaticConfigType))
                return response(message, ERDM_NackReason.INVALID_STATIC_CONFIG_TYPE);
            setScope(scope);
            return response(message);
        }
        return base.handleRequest(message);
    }

    private void setScope(GetSetComponentScope scope)
    {
        object index = scope.ScopeSlot;
        scopeDict.AddOrUpdate(index, scope, (_, _) => scope);
        ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.COMPONENT_SCOPE, scopeDict, index);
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

    /// <summary>
    /// Sets the Scope of <paramref name="slot"/> and the static Broker it connects to; without <paramref name="staticBroker"/> the
    /// Component looks for the Broker of the Scope over DNS-SD. An empty Scope removes the Scope of the slot.
    /// </summary>
    public async Task<bool> SetScope(ushort slot, string scope, IPAddress staticBroker = null, ushort staticBrokerPort = 0)
    {
        scope ??= string.Empty;
        if (slot == 0)
            throw new ArgumentOutOfRangeException(nameof(slot), "Scope slots start at 1");
        if (Encoding.UTF8.GetByteCount(scope) > MaxScopeBytes)
            throw new ArgumentOutOfRangeException(nameof(scope), $"A Scope has at most {MaxScopeBytes} octets");
        var value = new GetSetComponentScope(slot, scope, staticBroker, staticBroker is null ? (ushort)0 : staticBrokerPort);
        if (ParentGeneratedDevice is not null)
        {
            if (!scopeDict.ContainsKey(slot))
                return false;
            setScope(value);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.COMPONENT_SCOPE, value);
        return false;
    }
}
