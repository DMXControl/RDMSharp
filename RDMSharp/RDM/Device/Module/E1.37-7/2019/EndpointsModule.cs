using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class EndpointsModule : AbstractParameterIDModule
{
    private const string _moduleName = "Endpoints";
    private const string _moduleDisplayName = "Endpoints";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.ENDPOINT_LIST,
        ERDM_Parameter.ENDPOINT_LIST_CHANGE,
        ERDM_Parameter.IDENTIFY_ENDPOINT,
        ERDM_Parameter.ENDPOINT_TO_UNIVERSE,
        ERDM_Parameter.ENDPOINT_MODE,
        ERDM_Parameter.ENDPOINT_LABEL,
        ERDM_Parameter.RDM_TRAFFIC_ENABLE,
        ERDM_Parameter.DISCOVERY_STATE,
        ERDM_Parameter.BACKGROUND_DISCOVERY,
        ERDM_Parameter.ENDPOINT_TIMING,
        ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION,
        ERDM_Parameter.ENDPOINT_RESPONDERS,
        ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE,
        ERDM_Parameter.BINDING_CONTROL_FIELDS,
        ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY,
        ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION
    };

    /// <summary>The parameters that can be set per endpoint (E1.37-7 6.3 - 6.10); BROADCAST_ENDPOINT sets all endpoints.</summary>
    private static readonly HashSet<ERDM_Parameter> _settableEndpointParameters = new HashSet<ERDM_Parameter>
    {
        ERDM_Parameter.IDENTIFY_ENDPOINT,
        ERDM_Parameter.ENDPOINT_TO_UNIVERSE,
        ERDM_Parameter.ENDPOINT_MODE,
        ERDM_Parameter.ENDPOINT_LABEL,
        ERDM_Parameter.RDM_TRAFFIC_ENABLE,
        ERDM_Parameter.DISCOVERY_STATE,
        ERDM_Parameter.BACKGROUND_DISCOVERY,
        ERDM_Parameter.ENDPOINT_TIMING,
    };

    /// <summary>The parameters that are answered per endpoint (E1.37-7 6.3 - 6.13), with the Endpoint ID as the index.</summary>
    private static readonly ERDM_Parameter[] _endpointParameters = _settableEndpointParameters.Concat(new[]
    {
        ERDM_Parameter.ENDPOINT_RESPONDERS,
        ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE,
    }).ToArray();

    /// <summary>E1.37-7 6.3 ff. (E1.33 Appendix A): in a SET, all endpoints of the device are set to the same value.</summary>
    public const ushort BROADCAST_ENDPOINT = 0xFFFF;
    /// <summary>E1.37-7 5.2: the highest Endpoint ID.</summary>
    public const ushort MAX_ENDPOINT_ID = 63999;
    /// <summary>E1.37-7 6.4: the highest Universe Number of a Standard Universe (0 is unpatched).</summary>
    public const ushort MAX_UNIVERSE = 63999;
    /// <summary>E1.37-7 6.8: the highest Device Count.</summary>
    private const ushort MAX_DEVICE_COUNT = 63999;

    public override string DisplayName => _moduleDisplayName;

    // initialized with the field: the remote device can report a value before the constructor body has run
    private readonly ConcurrentDictionary<ushort, Endpoint> _endpoints = new ConcurrentDictionary<ushort, Endpoint>();
    public IReadOnlyCollection<Endpoint> Endpoints
    {
        get
        {
            return _endpoints.Values.ToList();
        }
    }

    /// <summary>The endpoint with the ID <paramref name="endpointId"/>, without copying the list of all endpoints.</summary>
    public bool TryGetEndpoint(ushort endpointId, out Endpoint endpoint)
        => _endpoints.TryGetValue(endpointId, out endpoint);

    internal void AddEndpoint(Endpoint endpoint)
    {
        if (endpoint is null)
            throw new ArgumentNullException(nameof(endpoint));
        if (endpoint.EndpointId == 0 || endpoint.EndpointId > MAX_ENDPOINT_ID)
            throw new ArgumentOutOfRangeException(nameof(endpoint), $"The Endpoint ID {endpoint.EndpointId} is not in the range 1 - {MAX_ENDPOINT_ID}.");
        if (!_endpoints.TryAdd(endpoint.EndpointId, endpoint))
            throw new ArgumentException($"An endpoint with the ID {endpoint.EndpointId} already exists.");

        // without a device the endpoint is part of the configuration the device starts with
        if (ParentGeneratedDevice is null)
            return;

        registerEndpoint(endpoint);
        publishEndpointAnswers(endpoint.EndpointId);
        ListChanged++;
        publishEndpointList();
    }
    internal void RemoveEndpoint(ushort endpointId)
    {
        if (!_endpoints.TryRemove(endpointId, out Endpoint endpoint))
            throw new ArgumentException($"No endpoint with the ID {endpointId} exists.");

        if (ParentGeneratedDevice is null)
            return;

        unregisterEndpoint(endpoint);
        publishEndpointAnswers(null);
        ListChanged++;
        publishEndpointList();
    }

    private uint listChanged;
    public uint ListChanged
    {
        get { return listChanged; }
        private set
        {
            if (listChanged == value)
                return;
            listChanged = value;
            OnPropertyChanged(nameof(ListChanged));
        }
    }

    private byte? _backgroundQueuedStatusPolicy;
    public byte? BackgroundQueuedStatusPolicy
    {
        get { return _backgroundQueuedStatusPolicy; }
        set
        {
            if (!value.HasValue)
                return;
            if (_backgroundQueuedStatusPolicy == value)
                return;
            _backgroundQueuedStatusPolicy = value;
            // a controller only follows the device: there is nothing to answer
            ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, new GetBackgroundQueuedStatusPolicyResponse(this._backgroundQueuedStatusPolicy.Value, (byte)this._backgroundQueuedStatusPolicyDescriptions.Count));
            OnPropertyChanged(nameof(BackgroundQueuedStatusPolicy));
        }
    }
    private readonly IDictionary<byte, string> _backgroundQueuedStatusPolicyDescriptions;
    public IReadOnlyDictionary<byte, string> BackgroundQueuedStatusPolicyDescriptions
    {
        get { return _backgroundQueuedStatusPolicyDescriptions.AsReadOnly(); }
    }
    private readonly IDictionary<byte, string> _timingDescriptions;
    public IReadOnlyDictionary<byte, string> TimingDescriptions
    {
        get { return _timingDescriptions.AsReadOnly(); }
    }

    // the answers of the generated device, per Endpoint ID
    private readonly ConcurrentDictionary<object, object> identifyDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> universeDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> modeDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> lableDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> rdmTraficDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> discoveryStateDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> backgroundDiscoveryDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> timingDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> respondersDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> responderListChangedDict = new ConcurrentDictionary<object, object>();

    private readonly ConcurrentDictionary<object, object> timingDescriptionDict = new ConcurrentDictionary<object, object>();
    private readonly ConcurrentDictionary<object, object> backgroundQueueStatusPolicyDescriptionDict = new ConcurrentDictionary<object, object>();

    /// <summary>The controller knows the endpoints of the device: an endpoint added later is read at once.</summary>
    private volatile bool remoteEndpointListKnown;

    public EndpointsModule(
        byte backgroundQueuedStatusPolicy,
        IDictionary<byte, string> backgroundQueuedStatusPolicyDescriptions,
        IDictionary<byte, string> timingDescriptions,
        IReadOnlyCollection<Endpoint> endpoints) : base(
        _moduleName,
        _moduleParameters)
    {
        _backgroundQueuedStatusPolicy = backgroundQueuedStatusPolicy;
        if (backgroundQueuedStatusPolicyDescriptions.Count > byte.MaxValue)
            throw new IndexOutOfRangeException($"Maximum lenght of {nameof(backgroundQueuedStatusPolicyDescriptions)} is {byte.MaxValue}");
        _backgroundQueuedStatusPolicyDescriptions = backgroundQueuedStatusPolicyDescriptions;

        if (timingDescriptions.Count > byte.MaxValue)
            throw new IndexOutOfRangeException($"Maximum lenght of {nameof(timingDescriptions)} is {byte.MaxValue}");
        _timingDescriptions = timingDescriptions;

        if (endpoints.Any(ep => ep.EndpointId == 0))
            throw new ArgumentOutOfRangeException(nameof(endpoints));

        foreach (var epoint in endpoints)
            _endpoints.TryAdd(epoint.EndpointId, epoint);
    }
    public EndpointsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
        _backgroundQueuedStatusPolicyDescriptions = new ConcurrentDictionary<byte, string>();
        _timingDescriptions = new ConcurrentDictionary<byte, string>();

        // the descriptions are kept with the device model (the same for all devices of the model): the device reports them only
        // when the model learns them, the ones it already knows are taken here. The values of the device itself follow with
        // ApplyCachedValues and ParameterChanged.
        foreach (var parameter in new[] { ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION })
            if (remoteDevice is not null && remoteDevice.TryGetParameterValue(parameter, out object value))
                ParameterChanged(parameter, value, null);
    }

    #region Generated device (responder)

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        foreach (var epoint in _endpoints.Values)
            registerEndpoint(epoint);

        foreach (var bDisc in _backgroundQueuedStatusPolicyDescriptions)
            backgroundQueueStatusPolicyDescriptionDict.TryAdd(bDisc.Key, new GetBackgroundQueuedStatusPolicyDescriptionResponse(bDisc.Key, bDisc.Value));

        foreach (var tDisc in _timingDescriptions)
            timingDescriptionDict.TryAdd(tDisc.Key, new GetEndpointTimingDescriptionResponse(tDisc.Key, tDisc.Value));

        publishEndpointAnswers(null);

        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION, backgroundQueueStatusPolicyDescriptionDict);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION, timingDescriptionDict);

        // BINDING_CONTROL_FIELDS is answered in handleRequest: it has two identifiers (endpoint and responder UID)
        if (this._backgroundQueuedStatusPolicy.HasValue)
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, new GetBackgroundQueuedStatusPolicyResponse(this._backgroundQueuedStatusPolicy.Value, (byte)this._backgroundQueuedStatusPolicyDescriptions.Count));

        publishEndpointList();
    }

    private ConcurrentDictionary<object, object> answersOf(ERDM_Parameter parameter)
    {
        switch (parameter)
        {
            case ERDM_Parameter.IDENTIFY_ENDPOINT: return identifyDict;
            case ERDM_Parameter.ENDPOINT_TO_UNIVERSE: return universeDict;
            case ERDM_Parameter.ENDPOINT_MODE: return modeDict;
            case ERDM_Parameter.ENDPOINT_LABEL: return lableDict;
            case ERDM_Parameter.RDM_TRAFFIC_ENABLE: return rdmTraficDict;
            case ERDM_Parameter.DISCOVERY_STATE: return discoveryStateDict;
            case ERDM_Parameter.BACKGROUND_DISCOVERY: return backgroundDiscoveryDict;
            case ERDM_Parameter.ENDPOINT_TIMING: return timingDict;
            case ERDM_Parameter.ENDPOINT_RESPONDERS: return respondersDict;
            case ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE: return responderListChangedDict;
        }
        return null;
    }

    /// <summary>The answer of <paramref name="endpoint"/> for <paramref name="parameter"/>; <c>null</c> if the endpoint has no value.</summary>
    private object answerOf(Endpoint endpoint, ERDM_Parameter parameter)
    {
        ushort id = endpoint.EndpointId;
        switch (parameter)
        {
            case ERDM_Parameter.IDENTIFY_ENDPOINT:
                return endpoint.Identify is bool identify ? new GetSetIdentifyEndpoint(id, identify) : null;
            case ERDM_Parameter.ENDPOINT_TO_UNIVERSE:
                return endpoint.Universe is ushort universe ? new GetSetEndpointToUniverse(id, universe) : null;
            case ERDM_Parameter.ENDPOINT_MODE:
                return endpoint.Mode is ERDM_EndpointMode mode ? new GetSetEndpointMode(id, mode) : null;
            case ERDM_Parameter.ENDPOINT_LABEL:
                return endpoint.Lable is string label ? new GetSetEndpointLabel(id, label) : null;
            case ERDM_Parameter.RDM_TRAFFIC_ENABLE:
                return endpoint.RDMTraffic is bool traffic ? new GetSetEndpointRDMTrafficEnable(id, traffic) : null;
            case ERDM_Parameter.DISCOVERY_STATE:
                if (endpoint.DiscoveryState is not ERDM_DiscoveryState state)
                    return null;
                // E1.37-7 6.8: without a count the Device Count is DISCOVERY_COUNT_INCOMPLETE before the first discovery, else DISCOVERY_COUNT_UNKNOWN
                ushort count = endpoint.DiscoveryStateCount ?? (state == ERDM_DiscoveryState.INCOMPLETE ? (ushort)0x0000 : (ushort)0xFFFF);
                return new GetDiscoveryStateResponse(id, count, state);
            case ERDM_Parameter.BACKGROUND_DISCOVERY:
                return endpoint.BackgroundDiscovery is bool background ? new GetSetEndpointBackgroundDiscovery(id, background) : null;
            case ERDM_Parameter.ENDPOINT_TIMING:
                return endpoint.Timing is byte timing ? new GetEndpointTimingResponse(id, timing, (byte)this._timingDescriptions.Count) : null;
            case ERDM_Parameter.ENDPOINT_RESPONDERS:
                return new GetEndpointRespondersResponse(id, endpoint.ResponderListChanged, endpoint.Responders.ToArray());
            case ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE:
                return new GetEndpointResponderListChangeResponse(id, endpoint.ResponderListChanged);
        }
        return null;
    }

    /// <summary>Writes the answer of <paramref name="endpoint"/> for <paramref name="parameter"/>; <c>true</c> if it changed.</summary>
    private bool updateAnswer(Endpoint endpoint, ERDM_Parameter parameter)
    {
        var dict = answersOf(parameter);
        if (dict is null)
            return false;
        object answer = answerOf(endpoint, parameter);
        if (answer is null)
            return dict.TryRemove(endpoint.EndpointId, out _);
        dict[endpoint.EndpointId] = answer;
        return true;
    }

    private void registerEndpoint(Endpoint endpoint)
    {
        foreach (var parameter in _endpointParameters)
            updateAnswer(endpoint, parameter);
        // never subscribed twice
        endpoint.PropertyChanged -= Endpoint_PropertyChanged;
        endpoint.PropertyChanged += Endpoint_PropertyChanged;
    }
    private void unregisterEndpoint(Endpoint endpoint)
    {
        endpoint.PropertyChanged -= Endpoint_PropertyChanged;
        foreach (var parameter in _endpointParameters)
            answersOf(parameter).TryRemove(endpoint.EndpointId, out _);
    }

    /// <summary>Hands the answers of all endpoints to the device; <paramref name="changedEndpoint"/>: only the answers of this endpoint changed.</summary>
    private void publishEndpointAnswers(ushort? changedEndpoint)
    {
        foreach (var parameter in _endpointParameters)
            ParentGeneratedDevice.setParameterValue(parameter, answersOf(parameter), changedEndpoint);
    }

    private void publishEndpointList()
    {
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.ENDPOINT_LIST, new GetEndpointListResponse(listChanged, _endpoints.Values.Select(ep => new EndpointDescriptor(ep.EndpointId, ep.Type)).ToArray()));
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.ENDPOINT_LIST_CHANGE, listChanged);
    }

    private void Endpoint_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (sender is not Endpoint endpoint || ParentGeneratedDevice is null)
            return;
        // an endpoint that is no longer on the device is not answered
        if (!_endpoints.TryGetValue(endpoint.EndpointId, out var known) || !ReferenceEquals(known, endpoint))
            return;

        ERDM_Parameter[] parameters;
        switch (e.PropertyName)
        {
            case nameof(Endpoint.Identify): parameters = new[] { ERDM_Parameter.IDENTIFY_ENDPOINT }; break;
            case nameof(Endpoint.Universe): parameters = new[] { ERDM_Parameter.ENDPOINT_TO_UNIVERSE }; break;
            case nameof(Endpoint.Mode): parameters = new[] { ERDM_Parameter.ENDPOINT_MODE }; break;
            case nameof(Endpoint.Lable): parameters = new[] { ERDM_Parameter.ENDPOINT_LABEL }; break;
            case nameof(Endpoint.RDMTraffic): parameters = new[] { ERDM_Parameter.RDM_TRAFFIC_ENABLE }; break;
            case nameof(Endpoint.DiscoveryState):
            case nameof(Endpoint.DiscoveryStateCount): parameters = new[] { ERDM_Parameter.DISCOVERY_STATE }; break;
            case nameof(Endpoint.BackgroundDiscovery): parameters = new[] { ERDM_Parameter.BACKGROUND_DISCOVERY }; break;
            case nameof(Endpoint.Timing): parameters = new[] { ERDM_Parameter.ENDPOINT_TIMING }; break;
            case nameof(Endpoint.Responders): parameters = new[] { ERDM_Parameter.ENDPOINT_RESPONDERS }; break;
            // the answer of ENDPOINT_RESPONDERS holds the List Change Number as well
            case nameof(Endpoint.ResponderListChanged): parameters = new[] { ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE, ERDM_Parameter.ENDPOINT_RESPONDERS }; break;
            default: return;
        }
        foreach (var parameter in parameters)
        {
            updateAnswer(endpoint, parameter);
            this.ParentGeneratedDevice.setParameterValue(parameter, answersOf(parameter), endpoint.EndpointId);
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        switch (parameter)
        {
            case ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY when command is ERDM_Command.SET_COMMAND:
            case ERDM_Parameter.BINDING_CONTROL_FIELDS when command is ERDM_Command.GET_COMMAND:
                return true;
        }
        if (command is ERDM_Command.SET_COMMAND && _settableEndpointParameters.Contains(parameter))
            return true;
        // a GET is answered from the stored values, the module only refuses an endpoint that does not exist (E1.37-7: NR_ENDPOINT_NUMBER_INVALID)
        if (command is ERDM_Command.GET_COMMAND && _endpointParameters.Contains(parameter))
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        switch (message.Command)
        {
            case ERDM_Command.GET_COMMAND when message.Parameter == ERDM_Parameter.BINDING_CONTROL_FIELDS:
                return handleGetBindingControlFields(message);
            case ERDM_Command.GET_COMMAND:
                return handleGetOfAnEndpoint(message);
            case ERDM_Command.SET_COMMAND when message.Parameter == ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY:
                return handleSetBackgroundQueuedStatusPolicy(message);
            case ERDM_Command.SET_COMMAND:
                return handleSetOfAnEndpoint(message);
        }
        return null;
    }

    /// <summary>
    /// GET of a per endpoint parameter: refuses what the stored values can not answer, <c>null</c> (answered by the device from the
    /// stored values) otherwise.
    /// </summary>
    private RDMMessage handleGetOfAnEndpoint(RDMMessage message)
    {
        if (message.ParameterData is null || message.ParameterData.Length == 0)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        // the Endpoint ID is the only field: a value the define does not allow (e.g. NULL_ENDPOINT) is no valid endpoint
        if (!tryGetEndpointId(message.Value, out ushort endpointId) || !_endpoints.TryGetValue(endpointId, out Endpoint endpoint))
            return nack(message, ERDM_NackReason.ENDPOINT_NUMBER_INVALID);

        // E1.37-7 6.8 and 6.9: discovery is not available on an endpoint in Input Mode
        if (message.Parameter is ERDM_Parameter.DISCOVERY_STATE or ERDM_Parameter.BACKGROUND_DISCOVERY && endpoint.Mode == ERDM_EndpointMode.INPUT)
            return nack(message, ERDM_NackReason.INVALID_ENDPOINT_MODE);

        return null;
    }

    private RDMMessage handleSetOfAnEndpoint(RDMMessage message)
    {
        object value = message.Value;
        if (value is null || !tryGetEndpointId(value, out ushort endpointId))
            return nack(message, ERDM_NackReason.FORMAT_ERROR);

        Endpoint[] targets;
        if (endpointId == BROADCAST_ENDPOINT)
            targets = _endpoints.Values.ToArray();
        else if (_endpoints.TryGetValue(endpointId, out Endpoint endpoint))
            targets = new[] { endpoint };
        else
            return nack(message, ERDM_NackReason.ENDPOINT_NUMBER_INVALID);

        switch (value)
        {
            // E1.37-7 6.4: 0 (unpatched) - 63999; 0xFFFF (Composite Universe) can not be set
            case GetSetEndpointToUniverse universe when universe.Universe > MAX_UNIVERSE:
                return nack(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            // E1.37-7 6.5: a mode that is not a valid action
            case GetSetEndpointMode mode when !Enum.IsDefined(typeof(ERDM_EndpointMode), mode.EndpointMode):
                return nack(message, ERDM_NackReason.ACTION_NOT_SUPPORTED);
            // E1.37-7 6.10: the settings are numbered from 1 to the number of settings
            case SetEndpointTimingRequest timing when !_timingDescriptions.ContainsKey(timing.TimingId):
                return nack(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            // E1.37-7 6.8: DISCOVERY_INCOMPLETE or an out of range value
            case SetDiscoveryStateRequest discovery when !isSettableDiscoveryState(discovery.DiscoveryState):
                return nack(message, ERDM_NackReason.ACTION_NOT_SUPPORTED);
        }

        // E1.37-7 6.8 and 6.9: no discovery on an endpoint in Input Mode; to all endpoints only the ones it is available on
        if (value is SetDiscoveryStateRequest or GetSetEndpointBackgroundDiscovery)
        {
            if (endpointId != BROADCAST_ENDPOINT && targets[0].Mode == ERDM_EndpointMode.INPUT)
                return nack(message, ERDM_NackReason.INVALID_ENDPOINT_MODE);
            targets = targets.Where(ep => ep.Mode != ERDM_EndpointMode.INPUT).ToArray();
        }

#if DEBUG
        if (message.SourceUID.Equals(new UID(0xeeee, 0xf0f0f0f0)))
            throw new System.Exception("Simulated hardware fault for testing purposes.");
#endif
        foreach (var target in targets)
            apply(target, value);

        // the answer holds the Endpoint ID of the request
        return new RDMMessage()
        {
            SourceUID = message.DestUID,
            DestUID = message.SourceUID,
            Command = ERDM_Command.SET_COMMAND_RESPONSE,
            Parameter = message.Parameter,
            ParameterData = Tools.ValueToData(endpointId)
        };
    }

    private static bool isSettableDiscoveryState(ERDM_DiscoveryState state)
    {
        switch (state)
        {
            case ERDM_DiscoveryState.INCREMENTAL:
            case ERDM_DiscoveryState.FULL:
            case ERDM_DiscoveryState.NOT_ACTIVE:
                return true;
        }
        // E1.37-7 Table A-2: manufacturer specific states
        return (byte)state >= 0x80 && (byte)state <= 0xDF;
    }

    private static void apply(Endpoint endpoint, object value)
    {
        switch (value)
        {
            case GetSetIdentifyEndpoint identify:
                endpoint.Identify = identify.IdentifyState;
                break;
            case GetSetEndpointToUniverse universe:
                endpoint.Universe = universe.Universe;
                break;
            case GetSetEndpointMode mode:
                endpoint.Mode = mode.EndpointMode;
                break;
            case GetSetEndpointLabel label:
                endpoint.Lable = label.EndpointLabel;
                break;
            case GetSetEndpointRDMTrafficEnable traffic:
                endpoint.RDMTraffic = traffic.RDMTrafficEnabled;
                break;
            case SetDiscoveryStateRequest discovery:
                endpoint.RunDiscovery(discovery.DiscoveryState, MAX_DEVICE_COUNT);
                break;
            case GetSetEndpointBackgroundDiscovery background:
                endpoint.BackgroundDiscovery = background.BackgroundDiscovery;
                break;
            case SetEndpointTimingRequest timing:
                endpoint.Timing = timing.TimingId;
                break;
        }
    }

    private RDMMessage handleGetBindingControlFields(RDMMessage message)
    {
        if (message.Value is not GetBindingAndControlFieldsRequest request)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        if (!_endpoints.TryGetValue(request.EndpointId, out Endpoint endpoint))
            return nack(message, ERDM_NackReason.ENDPOINT_NUMBER_INVALID);
        // E1.37-7 6.14: a UID that does not exist for that endpoint
        if (!endpoint.KnowsResponder(request.UID))
            return nack(message, ERDM_NackReason.UNKNOWN_UID);

        GetBindingAndControlFieldsResponse payload;
        if (endpoint.BindingControlFields.TryGetValue(request.UID, out Endpoint.BindingControlField bindingControlField))
            payload = new GetBindingAndControlFieldsResponse(endpoint.EndpointId, bindingControlField.Uid, bindingControlField.ControlField, bindingControlField.BindingUid);
        else // a responder on the endpoint without control fields: none set, no Binding UID (all zeros)
            payload = new GetBindingAndControlFieldsResponse(endpoint.EndpointId, request.UID, 0, new UID(0, 0));

        return new RDMMessage()
        {
            SourceUID = message.DestUID,
            DestUID = message.SourceUID,
            Command = ERDM_Command.GET_COMMAND_RESPONSE,
            Parameter = message.Parameter,
            ParameterData = Tools.ValueToData(payload)
        };
    }

    private RDMMessage handleSetBackgroundQueuedStatusPolicy(RDMMessage message)
    {
        if (message.Value is not byte policyId)
            return nack(message, ERDM_NackReason.FORMAT_ERROR);
        // E1.37-7 7.1: the policies are numbered from 0
        if (policyId >= this._backgroundQueuedStatusPolicyDescriptions.Count)
            return nack(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
#if DEBUG
        if (message.SourceUID.Equals(new UID(0xeeee, 0xf0f0f0f0)))
            throw new System.Exception("Simulated hardware fault for testing purposes.");
#endif
        this.BackgroundQueuedStatusPolicy = policyId;
        return new RDMMessage()
        {
            SourceUID = message.DestUID,
            DestUID = message.SourceUID,
            Command = ERDM_Command.SET_COMMAND_RESPONSE,
            Parameter = message.Parameter
        };
    }

    private static RDMMessage nack(RDMMessage request, ERDM_NackReason reason)
        => new RDMMessage(reason)
        {
            SourceUID = request.DestUID,
            DestUID = request.SourceUID,
            Command = request.Command | ERDM_Command.RESPONSE,
            Parameter = request.Parameter
        };

    /// <summary>The Endpoint ID of a request or an answer of the endpoint parameters.</summary>
    private static bool tryGetEndpointId(object value, out ushort endpointId)
    {
        switch (value)
        {
            case ushort id: endpointId = id; return true;
            case GetSetIdentifyEndpoint v: endpointId = v.EndpointId; return true;
            case GetSetEndpointToUniverse v: endpointId = v.EndpointId; return true;
            case GetSetEndpointMode v: endpointId = v.EndpointId; return true;
            case GetSetEndpointLabel v: endpointId = v.EndpointId; return true;
            case GetSetEndpointRDMTrafficEnable v: endpointId = v.EndpointId; return true;
            case SetDiscoveryStateRequest v: endpointId = v.EndpointId; return true;
            case GetDiscoveryStateResponse v: endpointId = v.EndpointId; return true;
            case GetSetEndpointBackgroundDiscovery v: endpointId = v.EndpointId; return true;
            case SetEndpointTimingRequest v: endpointId = v.EndpointId; return true;
            case GetEndpointTimingResponse v: endpointId = v.EndpointId; return true;
            case GetEndpointRespondersResponse v: endpointId = v.EndpointId; return true;
            case GetEndpointResponderListChangeResponse v: endpointId = v.EndpointId; return true;
        }
        endpointId = 0;
        return false;
    }

    #endregion

    #region Remote device (controller)

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        // the generated device: the endpoints are the source of its values, there is nothing to follow
        if (ParentRemoteDevice is null || newValue is null)
            return;
        // reported before the constructor has run to its end: the constructor takes the values the device has
        if (_timingDescriptions is null || _backgroundQueuedStatusPolicyDescriptions is null)
            return;

        if (newValue is ConcurrentDictionary<object, object> dict)
        {
            if (index is null)
            {
                // all values of an indexed parameter at once (e.g. the descriptions the device model already knew)
                foreach (var pair in dict)
                    ParameterChanged(parameter, pair.Value, pair.Key);
                return;
            }
            if (!dict.TryGetValue(index, out newValue) || newValue is null)
                return;
        }

        switch (parameter)
        {
            case ERDM_Parameter.ENDPOINT_LIST when newValue is GetEndpointListResponse list:
                updateRemoteEndpointList(list);
                return;

            case ERDM_Parameter.ENDPOINT_LIST_CHANGE when newValue is uint listChangeNumber:
                ListChanged = listChangeNumber;
                // E1.37-7 6.2: a changed number means a changed list
                if (!ParentRemoteDevice.TryGetParameterValue(ERDM_Parameter.ENDPOINT_LIST, out object cachedList)
                    || cachedList is not GetEndpointListResponse known || known.ListChangedNumber != listChangeNumber)
                    ParentRemoteDevice.RefreshSoon(ERDM_Parameter.ENDPOINT_LIST);
                return;

            case ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY when newValue is GetBackgroundQueuedStatusPolicyResponse policy:
                setRemoteBackgroundQueuedStatusPolicy(policy.PolicyId);
                return;

            case ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION when newValue is GetEndpointTimingDescriptionResponse timingDescription:
                if (setDescription(_timingDescriptions, timingDescription.TimingId, timingDescription.Description))
                    OnPropertyChanged(nameof(TimingDescriptions));
                return;

            case ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION when newValue is GetBackgroundQueuedStatusPolicyDescriptionResponse policyDescription:
                if (setDescription(_backgroundQueuedStatusPolicyDescriptions, policyDescription.PolicyId, policyDescription.Description))
                    OnPropertyChanged(nameof(BackgroundQueuedStatusPolicyDescriptions));
                return;
        }

        if (tryGetEndpointId(newValue, out ushort endpointId) && _endpoints.TryGetValue(endpointId, out Endpoint endpoint) && endpoint is RemoteEndpoint remoteEndpoint)
            applyToRemoteEndpoint(remoteEndpoint, parameter, newValue);
    }

    private void applyToRemoteEndpoint(RemoteEndpoint endpoint, ERDM_Parameter parameter, object value)
    {
        switch (parameter)
        {
            case ERDM_Parameter.IDENTIFY_ENDPOINT when value is GetSetIdentifyEndpoint identify:
                endpoint.Identify = identify.IdentifyState;
                break;

            case ERDM_Parameter.ENDPOINT_TO_UNIVERSE when value is GetSetEndpointToUniverse universe:
                endpoint.Universe = universe.Universe;
                break;

            case ERDM_Parameter.ENDPOINT_MODE when value is GetSetEndpointMode mode:
                endpoint.Mode = mode.EndpointMode;
                break;

            case ERDM_Parameter.ENDPOINT_LABEL when value is GetSetEndpointLabel label:
                endpoint.Lable = label.EndpointLabel;
                break;

            case ERDM_Parameter.RDM_TRAFFIC_ENABLE when value is GetSetEndpointRDMTrafficEnable traffic:
                endpoint.RDMTraffic = traffic.RDMTrafficEnabled;
                break;

            case ERDM_Parameter.DISCOVERY_STATE when value is GetDiscoveryStateResponse discovery:
                endpoint.DiscoveryStateCount = discovery.DeviceCount;
                endpoint.DiscoveryState = discovery.DiscoveryState;
                break;

            case ERDM_Parameter.BACKGROUND_DISCOVERY when value is GetSetEndpointBackgroundDiscovery background:
                endpoint.BackgroundDiscovery = background.BackgroundDiscovery;
                break;

            case ERDM_Parameter.ENDPOINT_TIMING when value is GetEndpointTimingResponse timing:
                endpoint.Timing = timing.TimingId;
                break;

            case ERDM_Parameter.ENDPOINT_RESPONDERS when value is GetEndpointRespondersResponse responders:
                endpoint.Responders = responders.UIDs ?? Array.Empty<UID>();
                endpoint.ResponderListChanged = responders.ListChangedNumber;
                break;

            case ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE when value is GetEndpointResponderListChangeResponse change:
                endpoint.ResponderListChanged = change.ListChangeNumber;
                // E1.37-7 6.13: a changed number means a changed list of responders
                if (ParentRemoteDevice.TryGetParameterValue(ERDM_Parameter.ENDPOINT_RESPONDERS, out object cached)
                    && cached is ConcurrentDictionary<object, object> cachedResponders
                    && cachedResponders.TryGetValue(endpoint.EndpointId, out object known)
                    && known is GetEndpointRespondersResponse knownResponders
                    && knownResponders.ListChangedNumber != change.ListChangeNumber)
                    ParentRemoteDevice.RefreshSoon(ERDM_Parameter.ENDPOINT_RESPONDERS);
                break;
        }
    }

    private void updateRemoteEndpointList(GetEndpointListResponse list)
    {
        var endpoints = list.Endpoints ?? Array.Empty<EndpointDescriptor>();
        var ids = new HashSet<ushort>(endpoints.Select(ep => ep.EndpointId));
        bool changed = false;
        bool added = false;
        foreach (EndpointDescriptor endpointDescriptor in endpoints)
        {
            if (_endpoints.ContainsKey(endpointDescriptor.EndpointId))
                continue;
            var endpoint = new RemoteEndpoint(this, endpointDescriptor.EndpointId, endpointDescriptor.EndpointType);
            if (!_endpoints.TryAdd(endpoint.EndpointId, endpoint))
                continue;
            applyCachedValues(endpoint);
            changed = added = true;
        }
        // E1.37-7 6.1: the list holds the endpoints that exist on the device
        foreach (ushort endpointId in _endpoints.Keys)
            if (!ids.Contains(endpointId) && _endpoints.TryRemove(endpointId, out _))
                changed = true;

        ListChanged = list.ListChangedNumber;
        if (changed)
            OnPropertyChanged(nameof(Endpoints));

        // an endpoint the device added later: its values are read now, not with the next regular update
        if (added && remoteEndpointListKnown)
        {
            var parameters = _endpointParameters.Where(IsSupportedByDevice).ToArray();
            if (parameters.Length != 0)
                ParentRemoteDevice.RefreshSoon(parameters);
        }
        remoteEndpointListKnown = true;
    }

    /// <summary>The values the device already reported of an endpoint that was not in the list until now.</summary>
    private void applyCachedValues(RemoteEndpoint endpoint)
    {
        foreach (var parameter in _endpointParameters)
        {
            if (ParentRemoteDevice.TryGetParameterValue(parameter, out object value)
                && value is ConcurrentDictionary<object, object> dict
                && dict.TryGetValue(endpoint.EndpointId, out object endpointValue)
                && endpointValue is not null)
                applyToRemoteEndpoint(endpoint, parameter, endpointValue);
        }
    }

    private static bool setDescription(IDictionary<byte, string> descriptions, byte id, string description)
    {
        if (descriptions.TryGetValue(id, out string known) && string.Equals(known, description))
            return false;
        descriptions[id] = description;
        return true;
    }

    private void setRemoteBackgroundQueuedStatusPolicy(byte policy)
    {
        if (_backgroundQueuedStatusPolicy == policy)
            return;
        _backgroundQueuedStatusPolicy = policy;
        OnPropertyChanged(nameof(BackgroundQueuedStatusPolicy));
    }

    /// <summary>
    /// SETs <paramref name="request"/> and, if the device acknowledges it, applies it to the endpoint (to all endpoints with
    /// <see cref="BROADCAST_ENDPOINT"/>). An endpoint the controller does not know is left as it is.
    /// </summary>
    private async Task<bool> setRemote(ERDM_Parameter parameter, object request, ushort endpointId, Action<RemoteEndpoint> apply)
    {
        if (ParentRemoteDevice is null)
            return false;
        if (!await ParentRemoteDevice.SetParameter(parameter, request))
            return false;

        IEnumerable<Endpoint> targets;
        if (endpointId == BROADCAST_ENDPOINT)
            // E1.37-7 6.8 and 6.9: to all endpoints the discovery is changed only on the ones not in Input Mode
            targets = parameter is ERDM_Parameter.DISCOVERY_STATE or ERDM_Parameter.BACKGROUND_DISCOVERY
                ? _endpoints.Values.Where(ep => ep.Mode != ERDM_EndpointMode.INPUT)
                : _endpoints.Values;
        else if (_endpoints.TryGetValue(endpointId, out Endpoint endpoint))
            targets = new[] { endpoint };
        else
            targets = Array.Empty<Endpoint>();

        foreach (var target in targets.OfType<RemoteEndpoint>())
            apply(target);
        return true;
    }

    public Task<bool> SetMode(ushort endpointId, ERDM_EndpointMode mode)
        => setRemote(ERDM_Parameter.ENDPOINT_MODE, new GetSetEndpointMode(endpointId, mode), endpointId, ep => ep.Mode = mode);

    public async Task<bool> SetDiscoveryState(ushort endpointId, ERDM_DiscoveryState discoveryState)
    {
        if (!await setRemote(ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(endpointId, discoveryState), endpointId, ep => ep.DiscoveryState = discoveryState))
            return false;
        // the device runs the discovery: its state, its count and the responders it found are read again
        var parameters = new[] { ERDM_Parameter.DISCOVERY_STATE, ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE, ERDM_Parameter.ENDPOINT_RESPONDERS }
            .Where(IsSupportedByDevice).ToArray();
        if (parameters.Length != 0)
            ParentRemoteDevice.RefreshSoon(parameters);
        return true;
    }

    public Task<bool> SetUniverse(ushort endpointId, ushort universe)
        => setRemote(ERDM_Parameter.ENDPOINT_TO_UNIVERSE, new GetSetEndpointToUniverse(endpointId, universe), endpointId, ep => ep.Universe = universe);

    public Task<bool> SetRDMTraffic(ushort endpointId, bool rdmTraffic)
        => setRemote(ERDM_Parameter.RDM_TRAFFIC_ENABLE, new GetSetEndpointRDMTrafficEnable(endpointId, rdmTraffic), endpointId, ep => ep.RDMTraffic = rdmTraffic);

    public Task<bool> SetIdentify(ushort endpointId, bool identify)
        => setRemote(ERDM_Parameter.IDENTIFY_ENDPOINT, new GetSetIdentifyEndpoint(endpointId, identify), endpointId, ep => ep.Identify = identify);

    public Task<bool> SetBackgroundDiscovery(ushort endpointId, bool backgroundDiscovery)
        => setRemote(ERDM_Parameter.BACKGROUND_DISCOVERY, new GetSetEndpointBackgroundDiscovery(endpointId, backgroundDiscovery), endpointId, ep => ep.BackgroundDiscovery = backgroundDiscovery);

    public Task<bool> SetTiming(ushort endpointId, byte timing)
        => setRemote(ERDM_Parameter.ENDPOINT_TIMING, new SetEndpointTimingRequest(endpointId, timing), endpointId, ep => ep.Timing = timing);

    /// <summary>ENDPOINT_LABEL (E1.37-7 6.6): the name of the endpoint, at most 32 characters (remote).</summary>
    public Task<bool> SetLabel(ushort endpointId, string label)
    {
        var request = new GetSetEndpointLabel(endpointId, label);
        return setRemote(ERDM_Parameter.ENDPOINT_LABEL, request, endpointId, ep => ep.Lable = request.EndpointLabel);
    }

    /// <summary>Sets the mode of all endpoints of the device (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetModeOfAll(ERDM_EndpointMode mode) => SetMode(BROADCAST_ENDPOINT, mode);
    /// <summary>Starts or stops the discovery on all endpoints of the device that are not in Input Mode (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetDiscoveryStateOfAll(ERDM_DiscoveryState discoveryState) => SetDiscoveryState(BROADCAST_ENDPOINT, discoveryState);
    /// <summary>Patches all endpoints of the device to <paramref name="universe"/> (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetUniverseOfAll(ushort universe) => SetUniverse(BROADCAST_ENDPOINT, universe);
    /// <summary>Enables or disables RDM traffic on all endpoints of the device (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetRDMTrafficOfAll(bool rdmTraffic) => SetRDMTraffic(BROADCAST_ENDPOINT, rdmTraffic);
    /// <summary>Identifies all endpoints of the device (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetIdentifyOfAll(bool identify) => SetIdentify(BROADCAST_ENDPOINT, identify);
    /// <summary>Enables or disables background discovery on all endpoints of the device that are not in Input Mode (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetBackgroundDiscoveryOfAll(bool backgroundDiscovery) => SetBackgroundDiscovery(BROADCAST_ENDPOINT, backgroundDiscovery);
    /// <summary>Sets the timing of all endpoints of the device (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetTimingOfAll(byte timing) => SetTiming(BROADCAST_ENDPOINT, timing);
    /// <summary>Sets the label of all endpoints of the device (BROADCAST_ENDPOINT).</summary>
    public Task<bool> SetLabelOfAll(string label) => SetLabel(BROADCAST_ENDPOINT, label);

    /// <summary>
    /// BINDING_CONTROL_FIELDS (E1.37-7 6.14): the control field and the binding UID of a responder on an endpoint, as the device
    /// learned them in discovery (remote). Asked when needed, not kept: there is one answer per responder. <c>null</c> if the device
    /// does not answer.
    /// </summary>
    public async Task<GetBindingAndControlFieldsResponse> GetBindingControlFields(ushort endpointId, UID responder)
        => await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.BINDING_CONTROL_FIELDS,
            new GetBindingAndControlFieldsRequest(endpointId, responder)) as GetBindingAndControlFieldsResponse;

    public async Task<bool> SetBackgroundQueuedStatusPolicy(byte backgroundQueuedStatusPolicy)
    {
        if (ParentRemoteDevice is null)
            return false;
        if (await ParentRemoteDevice.SetParameter(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, backgroundQueuedStatusPolicy))
        {
            setRemoteBackgroundQueuedStatusPolicy(backgroundQueuedStatusPolicy);
            return true;
        }
        return false;
    }

    #endregion

    protected override void OnDispose()
    {
        foreach (var endpoint in _endpoints.Values)
            endpoint.PropertyChanged -= Endpoint_PropertyChanged;
    }
}
