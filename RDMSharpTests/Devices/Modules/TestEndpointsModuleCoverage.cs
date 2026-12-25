using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.ComponentModel;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// ENDPOINT_* parameters of E1.37-7 (sections 6 and 7) on both sides: the generated device answers GET/SET, a remote
/// controller reads the endpoints and changes them. Each test that reads a device with a controller has a manufacturer
/// of its own, because a device model is kept per manufacturer, model and software.
/// </summary>
public class TestEndpointsModuleCoverage
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B00, 0x0001);
    private static readonly UID RESPONDER_A = new UID(0x4142, 0x00000001);
    private static readonly UID RESPONDER_B = new UID(0x4142, 0x00000002);
    private static readonly UID RESPONDER_C = new UID(0x4142, 0x00000003);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    #region Endpoint (model)

    [Test]
    public void TestEndpointPropertiesRaiseOnlyOnChange()
    {
        var endpoint = new TestEndpoint(7, ERDM_EndpointType.PHYSICAL);
        var changes = new List<string>();
        endpoint.PropertyChanged += (_, e) => changes.Add(e.PropertyName!);

        endpoint.Lable = "A";
        endpoint.Lable = "A";
        endpoint.Identify = true;
        endpoint.Identify = true;
        endpoint.Universe = 3;
        endpoint.Universe = 3;
        endpoint.Mode = ERDM_EndpointMode.OUTPUT;
        endpoint.Mode = ERDM_EndpointMode.OUTPUT;
        endpoint.RDMTraffic = true;
        endpoint.RDMTraffic = true;
        endpoint.DiscoveryState = ERDM_DiscoveryState.FULL;
        endpoint.DiscoveryState = ERDM_DiscoveryState.FULL;
        endpoint.DiscoveryStateCount = 4;
        endpoint.DiscoveryStateCount = 4;
        endpoint.BackgroundDiscovery = true;
        endpoint.BackgroundDiscovery = true;
        endpoint.Timing = 2;
        endpoint.Timing = 2;

        Assert.That(changes, Is.EqualTo(new[] {
            nameof(Endpoint.Lable), nameof(Endpoint.Identify), nameof(Endpoint.Universe), nameof(Endpoint.Mode),
            nameof(Endpoint.RDMTraffic), nameof(Endpoint.DiscoveryState), nameof(Endpoint.DiscoveryStateCount),
            nameof(Endpoint.BackgroundDiscovery), nameof(Endpoint.Timing) }));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoint.EndpointId, Is.EqualTo(7));
            Assert.That(endpoint.Type, Is.EqualTo(ERDM_EndpointType.PHYSICAL));
            Assert.That(endpoint.Lable, Is.EqualTo("A"));
            Assert.That(endpoint.Identify, Is.True);
            Assert.That(endpoint.Universe, Is.EqualTo(3));
            Assert.That(endpoint.Mode, Is.EqualTo(ERDM_EndpointMode.OUTPUT));
            Assert.That(endpoint.RDMTraffic, Is.True);
            Assert.That(endpoint.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.FULL));
            Assert.That(endpoint.DiscoveryStateCount, Is.EqualTo(4));
            Assert.That(endpoint.BackgroundDiscovery, Is.True);
            Assert.That(endpoint.Timing, Is.EqualTo(2));
        }
    }

    [Test]
    public void TestEndpointResponderListChangeNumber()
    {
        // E1.37-7 6.12: the List Change Number starts at 0 and is incremented by one each time the set of responders changes
        var endpoint = new TestEndpoint(1, ERDM_EndpointType.PHYSICAL);
        Assert.That(endpoint.ResponderListChanged, Is.Zero);
        var changes = new List<string>();
        endpoint.PropertyChanged += (_, e) => changes.Add(e.PropertyName!);

        endpoint.AddResponderPublic(RESPONDER_A);
        endpoint.AddResponderPublic(RESPONDER_A);
        endpoint.AddResponderPublic(RESPONDER_B);
        Assert.That(endpoint.Responders, Is.EquivalentTo(new[] { RESPONDER_A, RESPONDER_B }));
        Assert.That(endpoint.ResponderListChanged, Is.EqualTo(2), "adding a known responder changes nothing");

        endpoint.RemoveResponderPublic(RESPONDER_C);
        endpoint.RemoveResponderPublic(RESPONDER_A);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoint.Responders, Is.EquivalentTo(new[] { RESPONDER_B }));
            Assert.That(endpoint.ResponderListChanged, Is.EqualTo(3), "removing an unknown responder changes nothing");
            Assert.That(changes.Count(c => c == nameof(Endpoint.Responders)), Is.EqualTo(3));
            Assert.That(changes.Count(c => c == nameof(Endpoint.ResponderListChanged)), Is.EqualTo(3));
        }
    }

    [Test]
    public void TestEndpointBindingControlFields()
    {
        var endpoint = new TestEndpoint(1, ERDM_EndpointType.PHYSICAL);
        endpoint.SetBinding(RESPONDER_A, 0x0001, RESPONDER_B);
        endpoint.SetBinding(RESPONDER_A, 0x0002, RESPONDER_C);
        Assert.That(endpoint.BindingControlFields, Has.Count.EqualTo(1));
        var field = endpoint.BindingControlFields[RESPONDER_A];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(field.Uid, Is.EqualTo(RESPONDER_A));
            Assert.That(field.ControlField, Is.EqualTo(0x0002));
            Assert.That(field.BindingUid, Is.EqualTo(RESPONDER_C));
        }
        endpoint.RemoveBinding(RESPONDER_A);
        endpoint.RemoveBinding(RESPONDER_B);
        Assert.That(endpoint.BindingControlFields, Is.Empty);
    }

    [Test]
    public void TestEndpointToStringEqualsAndHashCode()
    {
        var a = new TestEndpoint(5, ERDM_EndpointType.VIRTUAL, "Five");
        var b = new TestEndpoint(5, ERDM_EndpointType.VIRTUAL, "Five");
        var c = new TestEndpoint(6, ERDM_EndpointType.VIRTUAL, "Five");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(a.ToString(), Does.Contain("Endpoint: 5").And.Contain("Lable: Five"));
            Assert.That(a.Equals((Endpoint)b), Is.True);
            Assert.That(a.Equals((Endpoint)c), Is.False);
            Assert.That(a.Equals((Endpoint?)null), Is.False);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }
        b.Identify = true;
        Assert.That(a.Equals((Endpoint)b), Is.False);
    }

    [Test]
    public void TestRemoteEndpointSettersWithoutValueDoNotAsk()
    {
        // a controller only changes what the device reported: without a value there is nothing to set
        var endpoint = new RemoteEndpoint(null!, 1, ERDM_EndpointType.PHYSICAL);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoint.SetMode(ERDM_EndpointMode.OUTPUT).Result, Is.False);
            Assert.That(endpoint.SetDiscoveryState(ERDM_DiscoveryState.FULL).Result, Is.False);
            Assert.That(endpoint.SetUniverse(2).Result, Is.False);
            Assert.That(endpoint.SetRDMTraffic(true).Result, Is.False);
            Assert.That(endpoint.SetIdentify(true).Result, Is.False);
            Assert.That(endpoint.SetBackgroundDiscovery(true).Result, Is.False);
            Assert.That(endpoint.SetTiming(1).Result, Is.False);
        }
    }

    [Test]
    public void TestRemoteEndpointResponderListChangedAndAddRemove()
    {
        var endpoint = new RemoteEndpoint(null!, 1, ERDM_EndpointType.PHYSICAL);
        endpoint.ResponderListChanged = 17;
        Assert.That(endpoint.ResponderListChanged, Is.EqualTo(17));
        endpoint.AddResponder(RESPONDER_A);
        endpoint.AddResponder(RESPONDER_B);
        endpoint.RemoveResponder(RESPONDER_A);
        Assert.That(endpoint.Responders, Is.EquivalentTo(new[] { RESPONDER_B }));

        endpoint.Responders = new[] { RESPONDER_B, RESPONDER_C };
        Assert.That(endpoint.Responders, Is.EquivalentTo(new[] { RESPONDER_B, RESPONDER_C }));
    }

    [Test]
    public void TestRemoteEndpointRespondersRemovesTheGoneResponders()
    {
        // E1.37-7 6.12: the list holds the responders of the endpoint, one that is gone is no longer in it
        var endpoint = new RemoteEndpoint(null!, 1, ERDM_EndpointType.PHYSICAL);
        endpoint.Responders = new[] { RESPONDER_A, RESPONDER_B, RESPONDER_C };
        endpoint.Responders = new[] { RESPONDER_A };
        Assert.That(endpoint.Responders, Is.EquivalentTo(new[] { RESPONDER_A }));
    }

    #endregion

    #region Module construction

    [Test]
    public void TestModuleRejectsInvalidConstruction()
    {
        // every byte value has a description: one more than the count field of the answer can hold
        var policies = Enumerable.Range(0, 256).ToDictionary(i => (byte)i, i => $"P{i}");
        var noEndpoints = Array.Empty<Endpoint>();
        using (Assert.EnterMultipleScope())
        {
            // E1.37-7 5.2: Endpoint ID 0x0000 is reserved and shall not be used
            Assert.Throws<ArgumentOutOfRangeException>(() => new EndpointsModule(0, specPolicies(), timings(), new Endpoint[] { new TestEndpoint(0, ERDM_EndpointType.VIRTUAL) }));
            Assert.Throws<IndexOutOfRangeException>(() => new EndpointsModule(0, policies, timings(), noEndpoints));
            Assert.Throws<IndexOutOfRangeException>(() => new EndpointsModule(0, specPolicies(), policies, noEndpoints));
        }
    }

    [Test]
    public void TestModuleKeepsItsConfiguration()
    {
        var module = new EndpointsModule(2, specPolicies(), timings(), new Endpoint[] { new TestEndpoint(1, ERDM_EndpointType.PHYSICAL) });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.DisplayName, Is.EqualTo("Endpoints"));
            Assert.That(module.Name, Is.EqualTo("Endpoints"));
            Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(2));
            Assert.That(module.BackgroundQueuedStatusPolicyDescriptions, Is.EquivalentTo(specPolicies()));
            Assert.That(module.TimingDescriptions, Is.EquivalentTo(timings()));
            Assert.That(module.Endpoints.Select(e => e.EndpointId), Is.EqualTo(new ushort[] { 1 }));
            Assert.That(module.ListChanged, Is.Zero);
            Assert.That(module.SupportedParameters, Does.Contain(ERDM_Parameter.ENDPOINT_LIST).And.Contain(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION));
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.IDENTIFY_ENDPOINT, ERDM_Command.SET_COMMAND), Is.True);
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.BINDING_CONTROL_FIELDS, ERDM_Command.GET_COMMAND), Is.True);
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, ERDM_Command.SET_COMMAND), Is.True);
            // a GET is answered from the stored values, the module refuses an endpoint that does not exist
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.IDENTIFY_ENDPOINT, ERDM_Command.GET_COMMAND), Is.True);
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION, ERDM_Command.GET_COMMAND), Is.False);
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.ENDPOINT_LIST, ERDM_Command.GET_COMMAND), Is.False);
        }
        module.BackgroundQueuedStatusPolicy = null;
        Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(2), "null is ignored");
    }

    #endregion

    #region Generated device (responder)

    [Test]
    public void TestGeneratedEndpointListAndListChange()
    {
        var uid = new UID(0x7B01, 0x0001);
        using var generated = createGenerated(uid, out var module, out _);

        // E1.37-7 6.2: upon start-up the List Change Number is 0
        var response = get(generated, uid, ERDM_Parameter.ENDPOINT_LIST_CHANGE);
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(0u));

        response = get(generated, uid, ERDM_Parameter.ENDPOINT_LIST);
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        var list = (GetEndpointListResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.ListChangedNumber, Is.Zero);
            Assert.That(list.Endpoints.Select(e => (e.EndpointId, e.EndpointType)),
                Is.EquivalentTo(new[] { ((ushort)1, ERDM_EndpointType.PHYSICAL), ((ushort)2, ERDM_EndpointType.PHYSICAL), ((ushort)3, ERDM_EndpointType.VIRTUAL) }));
        }

        // incremented by one each time the set of endpoints changes
        var changed = new List<string>();
        module.PropertyChanged += (_, e) => changed.Add(e.PropertyName!);
        module.AddEndpoint(new TestEndpoint(4, ERDM_EndpointType.VIRTUAL, "Four"));
        Assert.That(module.ListChanged, Is.EqualTo(1));
        Assert.That(get(generated, uid, ERDM_Parameter.ENDPOINT_LIST_CHANGE).Value, Is.EqualTo(1u));
        list = (GetEndpointListResponse)get(generated, uid, ERDM_Parameter.ENDPOINT_LIST).Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.ListChangedNumber, Is.EqualTo(1));
            Assert.That(list.Endpoints.Select(e => e.EndpointId), Is.EquivalentTo(new ushort[] { 1, 2, 3, 4 }));
        }

        Assert.Throws<ArgumentException>(() => module.AddEndpoint(new TestEndpoint(4, ERDM_EndpointType.VIRTUAL)));
        Assert.Throws<ArgumentException>(() => module.RemoveEndpoint(99));
        Assert.That(module.ListChanged, Is.EqualTo(1), "a refused change does not count");

        module.RemoveEndpoint(4);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.ListChanged, Is.EqualTo(2));
            Assert.That(get(generated, uid, ERDM_Parameter.ENDPOINT_LIST_CHANGE).Value, Is.EqualTo(2u));
            Assert.That(((GetEndpointListResponse)get(generated, uid, ERDM_Parameter.ENDPOINT_LIST).Value).Endpoints.Select(e => e.EndpointId),
                Is.EquivalentTo(new ushort[] { 1, 2, 3 }));
            Assert.That(changed, Has.Exactly(2).EqualTo(nameof(EndpointsModule.ListChanged)));
        }
    }

    [Test]
    public void TestGeneratedGetValuesOfAnEndpoint()
    {
        var uid = new UID(0x7B01, 0x0002);
        using var generated = createGenerated(uid, out _, out _);

        var identify = (GetSetIdentifyEndpoint)getAck(generated, uid, ERDM_Parameter.IDENTIFY_ENDPOINT, (ushort)1);
        var universe = (GetSetEndpointToUniverse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, (ushort)1);
        var mode = (GetSetEndpointMode)getAck(generated, uid, ERDM_Parameter.ENDPOINT_MODE, (ushort)2);
        var label = (GetSetEndpointLabel)getAck(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, (ushort)1);
        var traffic = (GetSetEndpointRDMTrafficEnable)getAck(generated, uid, ERDM_Parameter.RDM_TRAFFIC_ENABLE, (ushort)1);
        var discovery = (GetDiscoveryStateResponse)getAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, (ushort)1);
        var background = (GetSetEndpointBackgroundDiscovery)getAck(generated, uid, ERDM_Parameter.BACKGROUND_DISCOVERY, (ushort)1);
        var timing = (GetEndpointTimingResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TIMING, (ushort)1);
        var timingDescription = (GetEndpointTimingDescriptionResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION, (byte)2);
        var responders = (GetEndpointRespondersResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_RESPONDERS, (ushort)1);
        var responderListChange = (GetEndpointResponderListChangeResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE, (ushort)1);
        var policy = (GetBackgroundQueuedStatusPolicyResponse)get(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY).Value;
        var policyDescription = (GetBackgroundQueuedStatusPolicyDescriptionResponse)getAck(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION, (byte)1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((identify.EndpointId, identify.IdentifyState), Is.EqualTo(((ushort)1, false)));
            Assert.That((universe.EndpointId, universe.Universe), Is.EqualTo(((ushort)1, (ushort)10)));
            Assert.That((mode.EndpointId, mode.EndpointMode), Is.EqualTo(((ushort)2, ERDM_EndpointMode.INPUT)));
            Assert.That((label.EndpointId, label.EndpointLabel), Is.EqualTo(((ushort)1, "Output 1")));
            Assert.That(traffic.RDMTrafficEnabled, Is.True);
            Assert.That((discovery.EndpointId, discovery.DeviceCount, discovery.DiscoveryState), Is.EqualTo(((ushort)1, (ushort)2, ERDM_DiscoveryState.NOT_ACTIVE)));
            Assert.That(background.BackgroundDiscovery, Is.True);
            // E1.37-7 6.10: current setting and the number of settings available
            Assert.That((timing.EndpointId, timing.TimingId, timing.Timings), Is.EqualTo(((ushort)1, (byte)1, (byte)2)));
            Assert.That((timingDescription.TimingId, timingDescription.Description), Is.EqualTo(((byte)2, "Slow")));
            Assert.That(responders.EndpointId, Is.EqualTo(1));
            Assert.That(responders.UIDs, Is.EquivalentTo(new[] { RESPONDER_A, RESPONDER_B }));
            Assert.That(responders.ListChangedNumber, Is.EqualTo(2));
            Assert.That((responderListChange.EndpointId, responderListChange.ListChangeNumber), Is.EqualTo(((ushort)1, 2u)));
            // E1.37-7 7.1: current policy and the number of policies
            Assert.That((policy.PolicyId, policy.Policies), Is.EqualTo(((byte)1, (byte)4)));
            Assert.That(policyDescription.Description, Is.EqualTo("Status Type Advisory and higher"));
        }
    }

    [Test]
    public void TestGeneratedSetChangesTheEndpointAndTheAnswer()
    {
        var uid = new UID(0x7B01, 0x0003);
        using var generated = createGenerated(uid, out _, out var endpoints);
        var ep1 = endpoints[0];

        setAck(generated, uid, ERDM_Parameter.IDENTIFY_ENDPOINT, new GetSetIdentifyEndpoint(1, true));
        setAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, new GetSetEndpointToUniverse(1, 5));
        setAck(generated, uid, ERDM_Parameter.ENDPOINT_MODE, new GetSetEndpointMode(1, ERDM_EndpointMode.DISABLED));
        setAck(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, new GetSetEndpointLabel(1, "Renamed"));
        setAck(generated, uid, ERDM_Parameter.RDM_TRAFFIC_ENABLE, new GetSetEndpointRDMTrafficEnable(1, false));
        setAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(1, ERDM_DiscoveryState.FULL));
        setAck(generated, uid, ERDM_Parameter.BACKGROUND_DISCOVERY, new GetSetEndpointBackgroundDiscovery(1, false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ep1.Identify, Is.True);
            Assert.That(ep1.Universe, Is.EqualTo(5));
            Assert.That(ep1.Mode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(ep1.Lable, Is.EqualTo("Renamed"));
            Assert.That(ep1.RDMTraffic, Is.False);
            // E1.37-7 6.8: the simulated discovery ends at once with the responders it found
            Assert.That(ep1.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(ep1.DiscoveryStateCount, Is.EqualTo(2));
            Assert.That(ep1.BackgroundDiscovery, Is.False);

            Assert.That(((GetSetIdentifyEndpoint)getAck(generated, uid, ERDM_Parameter.IDENTIFY_ENDPOINT, (ushort)1)).IdentifyState, Is.True);
            Assert.That(((GetSetEndpointToUniverse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, (ushort)1)).Universe, Is.EqualTo(5));
            Assert.That(((GetSetEndpointMode)getAck(generated, uid, ERDM_Parameter.ENDPOINT_MODE, (ushort)1)).EndpointMode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(((GetSetEndpointLabel)getAck(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, (ushort)1)).EndpointLabel, Is.EqualTo("Renamed"));
            Assert.That(((GetSetEndpointRDMTrafficEnable)getAck(generated, uid, ERDM_Parameter.RDM_TRAFFIC_ENABLE, (ushort)1)).RDMTrafficEnabled, Is.False);
            Assert.That(((GetDiscoveryStateResponse)getAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, (ushort)1)).DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(((GetSetEndpointBackgroundDiscovery)getAck(generated, uid, ERDM_Parameter.BACKGROUND_DISCOVERY, (ushort)1)).BackgroundDiscovery, Is.False);
        }
    }

    [Test]
    public void TestGeneratedDiscoveryCountChange()
    {
        var uid = new UID(0x7B01, 0x0004);
        using var generated = createGenerated(uid, out _, out var endpoints);
        endpoints[0].DiscoveryStateCount = 9;
        var discovery = (GetDiscoveryStateResponse)getAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, (ushort)1);
        Assert.That((discovery.DeviceCount, discovery.DiscoveryState), Is.EqualTo(((ushort)9, ERDM_DiscoveryState.NOT_ACTIVE)));
    }

    [Test]
    public void TestGeneratedRespondersChange()
    {
        var uid = new UID(0x7B01, 0x0005);
        using var generated = createGenerated(uid, out _, out var endpoints);
        endpoints[0].AddResponderPublic(RESPONDER_C);
        endpoints[0].RemoveResponderPublic(RESPONDER_A);

        var responders = (GetEndpointRespondersResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_RESPONDERS, (ushort)1);
        var change = (GetEndpointResponderListChangeResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE, (ushort)1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(responders.UIDs, Is.EquivalentTo(new[] { RESPONDER_B, RESPONDER_C }));
            Assert.That(responders.ListChangedNumber, Is.EqualTo(4));
            Assert.That(change.ListChangeNumber, Is.EqualTo(4));
        }
    }

    [Test]
    public void TestGeneratedBackgroundQueuedStatusPolicy()
    {
        var uid = new UID(0x7B01, 0x0006);
        using var generated = createGenerated(uid, out var module, out _);

        // E1.37-7 7.1: the policies are numbered from 0, the first four are STATUS_NONE .. STATUS_ERROR
        setAck(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, (byte)0);
        Assert.That(module.BackgroundQueuedStatusPolicy, Is.Zero);
        Assert.That(((GetBackgroundQueuedStatusPolicyResponse)get(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY).Value).PolicyId, Is.Zero);

        setAck(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, (byte)3);
        Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(3));

        var response = set(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, (byte)4);
        Assert.That((response.ResponseType, response.NackReason), Is.EqualTo((ERDM_ResponseType.NACK_REASON, (ERDM_NackReason?)ERDM_NackReason.DATA_OUT_OF_RANGE)));
        Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(3));

        // the value set on the device itself is answered as well
        module.BackgroundQueuedStatusPolicy = 2;
        Assert.That(((GetBackgroundQueuedStatusPolicyResponse)get(generated, uid, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY).Value).PolicyId, Is.EqualTo(2));
    }

    [Test]
    public void TestGeneratedBindingControlFields()
    {
        var uid = new UID(0x7B01, 0x0007);
        using var generated = createGenerated(uid, out _, out var endpoints);
        endpoints[0].SetBinding(RESPONDER_A, 0x0100, RESPONDER_B);

        var fields = (GetBindingAndControlFieldsResponse)getAck(generated, uid, ERDM_Parameter.BINDING_CONTROL_FIELDS, new GetBindingAndControlFieldsRequest(1, RESPONDER_A));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fields.EndpointId, Is.EqualTo(1));
            Assert.That(fields.UID, Is.EqualTo(RESPONDER_A));
            Assert.That(fields.ControlField, Is.EqualTo(0x0100));
            Assert.That(fields.BindingUID, Is.EqualTo(RESPONDER_B));
        }
    }

    [Test]
    public void TestModuleAnswersFormatErrorWithoutPayload()
    {
        // the device itself refuses a missing payload before the module sees it: the module is asked directly here
        var uid = new UID(0x7B01, 0x0008);
        using var generated = createGenerated(uid, out var module, out _);
        foreach (var (parameter, command) in new[] {
            (ERDM_Parameter.IDENTIFY_ENDPOINT, ERDM_Command.SET_COMMAND),
            (ERDM_Parameter.ENDPOINT_TIMING, ERDM_Command.SET_COMMAND),
            (ERDM_Parameter.BINDING_CONTROL_FIELDS, ERDM_Command.GET_COMMAND),
            (ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY, ERDM_Command.SET_COMMAND) })
        {
            var response = module.HandleRequest(request(uid, parameter, command, Array.Empty<byte>()));
            Assert.That(response, Is.Not.Null, parameter.ToString());
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON), parameter.ToString());
                Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR), parameter.ToString());
                Assert.That(response.Command, Is.EqualTo(command | ERDM_Command.RESPONSE), parameter.ToString());
                Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
                Assert.That(response.SourceUID, Is.EqualTo(uid));
            }
        }
        Assert.That(module.HandleRequest(request(uid, ERDM_Parameter.ENDPOINT_LIST, ERDM_Command.GET_COMMAND, Array.Empty<byte>())), Is.Null, "not handled by the module");
    }

    [Test]
    public void TestGeneratedSetOfAnUnknownEndpointIsRefused()
    {
        var uid = new UID(0x7B01, 0x0009);
        using var generated = createGenerated(uid, out _, out _);
        var response = set(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, new GetSetEndpointLabel(99, "Nobody"));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
    }

    #endregion

    #region Remote device (controller)

    [Test, MaxTime(90000)]
    public async Task TestRemoteReadsTheEndpoints()
    {
        var uid = new UID(0x7B10, 0x0001);
        using var generated = createGenerated(uid, out _, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3 && endpoint(module, 1).Timing.HasValue && endpoint(module, 1).Responders.Count == 2);

        var ep1 = endpoint(module, 1);
        var ep2 = endpoint(module, 2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Endpoints.Select(e => (e.EndpointId, e.Type)),
                Is.EquivalentTo(new[] { ((ushort)1, ERDM_EndpointType.PHYSICAL), ((ushort)2, ERDM_EndpointType.PHYSICAL), ((ushort)3, ERDM_EndpointType.VIRTUAL) }));
            Assert.That(module.Endpoints, Is.All.InstanceOf<RemoteEndpoint>());
            Assert.That(ep1.Lable, Is.EqualTo("Output 1"));
            Assert.That(ep1.Mode, Is.EqualTo(ERDM_EndpointMode.OUTPUT));
            Assert.That(ep1.Universe, Is.EqualTo(10));
            Assert.That(ep1.Identify, Is.False);
            Assert.That(ep1.RDMTraffic, Is.True);
            Assert.That(ep1.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(ep1.BackgroundDiscovery, Is.True);
            Assert.That(ep1.Timing, Is.EqualTo(1));
            Assert.That(ep1.Responders, Is.EquivalentTo(new[] { RESPONDER_A, RESPONDER_B }));
            Assert.That(ep1.ResponderListChanged, Is.EqualTo(2));
            Assert.That(ep2.Mode, Is.EqualTo(ERDM_EndpointMode.INPUT));
            Assert.That(ep2.Lable, Is.EqualTo("Input 2"));
            Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(1));
            Assert.That(module.ListChanged, Is.Zero);
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteSetsTheEndpoints()
    {
        var uid = new UID(0x7B11, 0x0001);
        using var generated = createGenerated(uid, out _, out var endpoints);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3 && endpoint(module, 1).Timing.HasValue && endpoint(module, 1).DiscoveryState.HasValue);
        var ep1 = endpoint(module, 1);
        var gen1 = endpoints[0];

        Assert.That(await ep1.SetMode(ERDM_EndpointMode.DISABLED), Is.True);
        Assert.That(await ep1.SetUniverse(42), Is.True);
        Assert.That(await ep1.SetIdentify(true), Is.True);
        Assert.That(await ep1.SetRDMTraffic(false), Is.True);
        Assert.That(await ep1.SetDiscoveryState(ERDM_DiscoveryState.INCREMENTAL), Is.True);
        Assert.That(await ep1.SetBackgroundDiscovery(false), Is.True);
        Assert.That(await ep1.SetTiming(2), Is.True);
        Assert.That(await ep1.SetLabel("Stage"), Is.True);
        // the device runs the discovery at once, the controller reads its state again
        await Wait.UntilAsync(() => ep1.DiscoveryState == ERDM_DiscoveryState.NOT_ACTIVE, 20000);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gen1.Mode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(gen1.Universe, Is.EqualTo(42));
            Assert.That(gen1.Identify, Is.True);
            Assert.That(gen1.RDMTraffic, Is.False);
            Assert.That(gen1.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(gen1.BackgroundDiscovery, Is.False);
            Assert.That(gen1.Timing, Is.EqualTo(2));
            Assert.That(gen1.Lable, Is.EqualTo("Stage"));

            Assert.That(ep1.Mode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(ep1.Universe, Is.EqualTo(42));
            Assert.That(ep1.Identify, Is.True);
            Assert.That(ep1.RDMTraffic, Is.False);
            Assert.That(ep1.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(ep1.BackgroundDiscovery, Is.False);
            Assert.That(ep1.Timing, Is.EqualTo(2));
            Assert.That(ep1.Lable, Is.EqualTo("Stage"));
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteSetOfAnUnknownEndpointFails()
    {
        var uid = new UID(0x7B12, 0x0001);
        using var generated = createGenerated(uid, out _, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await module.SetMode(99, ERDM_EndpointMode.OUTPUT), Is.False);
            Assert.That(await module.SetUniverse(99, 1), Is.False);
            Assert.That(await module.SetIdentify(99, true), Is.False);
            Assert.That(await module.SetRDMTraffic(99, true), Is.False);
            Assert.That(await module.SetDiscoveryState(99, ERDM_DiscoveryState.FULL), Is.False);
            Assert.That(await module.SetBackgroundDiscovery(99, true), Is.False);
            Assert.That(await module.SetTiming(99, 1), Is.False);
            Assert.That(await module.SetLabel(99, "Nobody"), Is.False);
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteSetsTheBackgroundQueuedStatusPolicy()
    {
        var uid = new UID(0x7B13, 0x0001);
        using var generated = createGenerated(uid, out var generatedModule, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        var changed = false;
        module.PropertyChanged += (_, e) => changed |= e.PropertyName == nameof(EndpointsModule.BackgroundQueuedStatusPolicy);

        Assert.That(await module.SetBackgroundQueuedStatusPolicy(3), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generatedModule.BackgroundQueuedStatusPolicy, Is.EqualTo(3));
            Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(3));
            Assert.That(changed, Is.True);
        }
        Assert.That(await module.SetBackgroundQueuedStatusPolicy(200), Is.False, "out of range");
        Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(3));
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteAsksForBindingControlFields()
    {
        var uid = new UID(0x7B14, 0x0001);
        using var generated = createGenerated(uid, out _, out var endpoints);
        endpoints[0].SetBinding(RESPONDER_A, 0x8000, RESPONDER_C);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3);

        var fields = await endpoint(module, 1).GetBindingControlFields(RESPONDER_A);
        Assert.That(fields, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fields!.EndpointId, Is.EqualTo(1));
            Assert.That(fields.UID, Is.EqualTo(RESPONDER_A));
            Assert.That(fields.ControlField, Is.EqualTo(0x8000));
            Assert.That(fields.BindingUID, Is.EqualTo(RESPONDER_C));
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteFollowsChangesOfTheDevice()
    {
        var uid = new UID(0x7B15, 0x0001);
        using var generated = createGenerated(uid, out var generatedModule, out var endpoints);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3 && endpoint(module, 1).Responders.Count == 2);
        var ep1 = endpoint(module, 1);

        endpoints[0].Identify = true;
        endpoints[0].Universe = 77;
        endpoints[0].Mode = ERDM_EndpointMode.DISABLED;
        endpoints[0].Lable = "Changed";
        endpoints[0].RDMTraffic = false;
        endpoints[0].DiscoveryState = ERDM_DiscoveryState.FULL;
        endpoints[0].BackgroundDiscovery = false;
        endpoints[0].AddResponderPublic(RESPONDER_C);

        await Wait.UntilAsync(() => ep1.Identify == true && ep1.Universe == 77 && ep1.Mode == ERDM_EndpointMode.DISABLED && ep1.Lable == "Changed"
            && ep1.RDMTraffic == false && ep1.DiscoveryState == ERDM_DiscoveryState.FULL && ep1.BackgroundDiscovery == false
            && ep1.Responders.Count == 3 && ep1.ResponderListChanged == 3, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ep1.Identify, Is.True);
            Assert.That(ep1.Universe, Is.EqualTo(77));
            Assert.That(ep1.Mode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(ep1.Lable, Is.EqualTo("Changed"));
            Assert.That(ep1.RDMTraffic, Is.False);
            Assert.That(ep1.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.FULL));
            Assert.That(ep1.BackgroundDiscovery, Is.False);
            Assert.That(ep1.Responders, Is.EquivalentTo(new[] { RESPONDER_A, RESPONDER_B, RESPONDER_C }));
            Assert.That(ep1.ResponderListChanged, Is.EqualTo(3));
        }

        generatedModule.AddEndpoint(new TestEndpoint(4, ERDM_EndpointType.VIRTUAL, "Four"));
        await Wait.UntilAsync(() => module.Endpoints.Any(e => e.EndpointId == 4) && module.ListChanged == 1, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Endpoints.Select(e => e.EndpointId), Does.Contain((ushort)4));
            Assert.That(module.ListChanged, Is.EqualTo(1));
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteFollowsATimingChangeOfTheDevice()
    {
        var uid = new UID(0x7B16, 0x0001);
        using var generated = createGenerated(uid, out _, out var endpoints);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Any(e => e.EndpointId == 1 && e.Timing == 1));

        endpoints[0].Timing = 2;
        await Wait.UntilAsync(() => module.Endpoints.Single(e => e.EndpointId == 1).Timing == 2, 20000);
        Assert.That(module.Endpoints.Single(e => e.EndpointId == 1).Timing, Is.EqualTo(2));
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteFollowsAResponderThatIsGone()
    {
        var uid = new UID(0x7B17, 0x0001);
        using var generated = createGenerated(uid, out _, out var endpoints);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Any(e => e.EndpointId == 1 && e.Responders.Count == 2));

        endpoints[0].RemoveResponderPublic(RESPONDER_A);
        await Wait.UntilAsync(() => module.Endpoints.Single(e => e.EndpointId == 1).Responders.Count == 1, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Endpoints.Single(e => e.EndpointId == 1).Responders, Is.EquivalentTo(new[] { RESPONDER_B }));
            Assert.That(((RemoteEndpoint)module.Endpoints.Single(e => e.EndpointId == 1)).ResponderListChanged, Is.EqualTo(3));
        }
    }

    #endregion

    #region Fixes of E1.37-7 behaviour

    [Test]
    public void TestEndpointHashCodeDoesNotChangeWithItsValues()
    {
        // an endpoint in a set or dictionary is found again after a value changed
        var endpoint = new TestEndpoint(9, ERDM_EndpointType.PHYSICAL, "Nine");
        var set = new HashSet<Endpoint> { endpoint };
        int hash = endpoint.GetHashCode();
        endpoint.Lable = "Changed";
        endpoint.Identify = true;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoint.GetHashCode(), Is.EqualTo(hash));
            Assert.That(set, Does.Contain(endpoint));
            Assert.That(new TestEndpoint(9, ERDM_EndpointType.PHYSICAL).GetHashCode(), Is.EqualTo(hash), "no label: no exception either");
        }
    }

    [Test]
    public void TestRemoteEndpointRespondersDoNotCountChanges()
    {
        // the List Change Number of a controller is the one of the device, following its list does not count
        var endpoint = new RemoteEndpoint(null!, 1, ERDM_EndpointType.PHYSICAL);
        endpoint.ResponderListChanged = 5;
        endpoint.Responders = new[] { RESPONDER_A, RESPONDER_B };
        endpoint.Responders = new[] { RESPONDER_C };
        endpoint.AddResponder(RESPONDER_A);
        endpoint.RemoveResponder(RESPONDER_A);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoint.Responders, Is.EquivalentTo(new[] { RESPONDER_C }));
            Assert.That(endpoint.ResponderListChanged, Is.EqualTo(5));
            Assert.That(endpoint.SetLabel("No module").Result, Is.False);
            Assert.That(endpoint.GetBindingControlFields(RESPONDER_A).Result, Is.Null);
        }
        endpoint.Mode = ERDM_EndpointMode.OUTPUT;
        Assert.That(endpoint.SetMode(ERDM_EndpointMode.INPUT).Result, Is.False, "without a module there is nobody to ask");
    }

    [Test]
    public void TestGeneratedRespondersAreThreadSafe()
    {
        var endpoint = new TestEndpoint(1, ERDM_EndpointType.PHYSICAL);
        Parallel.For(0, 2000, i =>
        {
            var uid = new UID(0x4142, (uint)(i % 50));
            if (i % 2 == 0)
                endpoint.AddResponderPublic(uid);
            else
                endpoint.RemoveResponderPublic(uid);
            _ = endpoint.Responders.Count;
        });
        Assert.That(endpoint.Responders, Has.Count.LessThanOrEqualTo(50));
    }

    [Test]
    public void TestGeneratedSetAnswersTheEndpointId()
    {
        // E1.37-7 6.3 ff.: the ACK of a SET holds the Endpoint ID of the request
        var uid = new UID(0x7C40, 0x0001);
        using var generated = createGenerated(uid, out _, out _);
        var response = set(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, new GetSetEndpointLabel(1, "Renamed"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Is.EqualTo(new byte[] { 0x00, 0x01 }));
        }
    }

    [Test]
    public void TestGeneratedGetOfNullOrBroadcastEndpointIsEndpointNumberInvalid()
    {
        // NULL_ENDPOINT is no valid endpoint, BROADCAST_ENDPOINT is only an All Call in a SET
        var uid = new UID(0x7C40, 0x0002);
        using var generated = createGenerated(uid, out _, out _);
        foreach (ushort endpointId in new ushort[] { 0x0000, EndpointsModule.BROADCAST_ENDPOINT })
        {
            var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.ENDPOINT_LABEL, ERDM_Command.GET_COMMAND,
                new byte[] { (byte)(endpointId >> 8), (byte)endpointId }));
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID), endpointId.ToString());
        }
    }

    [Test]
    public void TestGeneratedGetOfDiscoveryOnAnInputEndpointIsInvalidEndpointMode()
    {
        // E1.37-7 6.8 and 6.9: an endpoint in Input Mode answers NR_INVALID_ENDPOINT_MODE, GET as well
        var uid = new UID(0x7C40, 0x0003);
        using var generated = createGenerated(uid, out _, out _);
        foreach (var parameter in new[] { ERDM_Parameter.DISCOVERY_STATE, ERDM_Parameter.BACKGROUND_DISCOVERY })
            Assert.That(get(generated, uid, parameter, (ushort)2).NackReason, Is.EqualTo(ERDM_NackReason.INVALID_ENDPOINT_MODE), parameter.ToString());
    }

    [Test]
    public void TestGeneratedBroadcastDiscoverySkipsInputEndpoints()
    {
        var uid = new UID(0x7C40, 0x0004);
        using var generated = createGenerated(uid, out _, out var endpoints);
        setAck(generated, uid, ERDM_Parameter.BACKGROUND_DISCOVERY, new GetSetEndpointBackgroundDiscovery(EndpointsModule.BROADCAST_ENDPOINT, false));
        setAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, new GetSetEndpointToUniverse(EndpointsModule.BROADCAST_ENDPOINT, 7));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoints[0].BackgroundDiscovery, Is.False);
            Assert.That(endpoints[1].BackgroundDiscovery, Is.Null, "the input endpoint has no discovery");
            Assert.That(endpoints[2].BackgroundDiscovery, Is.False);
            Assert.That(endpoints.Select(e => e.Universe), Is.All.EqualTo(7));
            Assert.That(((GetSetEndpointToUniverse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, (ushort)3)).Universe, Is.EqualTo(7));
        }
    }

    [Test]
    public void TestGeneratedDiscoveryFullAndIncremental()
    {
        // E1.37-7 Table A-2: FULL clears the Endpoint Device List and discovers all, INCREMENTAL keeps it; both end not active
        var uid = new UID(0x7C40, 0x0005);
        using var generated = createGenerated(uid, out _, out var endpoints);
        var ep1 = endpoints[0];

        setAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(1, ERDM_DiscoveryState.INCREMENTAL));
        Assert.That(ep1.ResponderListChanged, Is.EqualTo(2), "an incremental discovery that finds nobody new changes nothing");

        setAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(1, ERDM_DiscoveryState.FULL));
        var discovery = (GetDiscoveryStateResponse)getAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, (ushort)1);
        var responders = (GetEndpointRespondersResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_RESPONDERS, (ushort)1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((discovery.DiscoveryState, discovery.DeviceCount), Is.EqualTo((ERDM_DiscoveryState.NOT_ACTIVE, (ushort)2)));
            Assert.That(responders.UIDs, Is.EquivalentTo(new[] { RESPONDER_A, RESPONDER_B }));
            Assert.That(responders.ListChangedNumber, Is.EqualTo(3));
            Assert.That(((GetEndpointResponderListChangeResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE, (ushort)1)).ListChangeNumber, Is.EqualTo(3));
        }

        // a bare endpoint without a count gets one with its first discovery
        setAck(generated, uid, ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(3, ERDM_DiscoveryState.FULL));
        Assert.That((endpoints[2].DiscoveryState, endpoints[2].DiscoveryStateCount), Is.EqualTo(((ERDM_DiscoveryState?)ERDM_DiscoveryState.NOT_ACTIVE, (ushort?)0)));
    }

    [Test]
    public void TestGeneratedInvalidModeIsActionNotSupported()
    {
        // E1.37-7 6.5: a mode that is not a valid action
        var uid = new UID(0x7C40, 0x0006);
        using var generated = createGenerated(uid, out _, out var endpoints);
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.ENDPOINT_MODE, ERDM_Command.SET_COMMAND, new byte[] { 0x00, 0x01, 0x07 }));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.ACTION_NOT_SUPPORTED));
        Assert.That(endpoints[0].Mode, Is.EqualTo(ERDM_EndpointMode.OUTPUT));
    }

    [Test]
    public void TestGeneratedAddAndRemoveKeepTheAnswers()
    {
        var uid = new UID(0x7C40, 0x0007);
        using var generated = createGenerated(uid, out var module, out _);
        var added = new TestEndpoint(4, ERDM_EndpointType.VIRTUAL, "Four") { Universe = 4, Mode = ERDM_EndpointMode.OUTPUT };
        module.AddEndpoint(added);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(((GetSetEndpointLabel)getAck(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, (ushort)4)).EndpointLabel, Is.EqualTo("Four"));
            Assert.That(((GetSetEndpointToUniverse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, (ushort)4)).Universe, Is.EqualTo(4));
            Assert.That(module.TryGetEndpoint(4, out var found), Is.True);
            Assert.That(found, Is.SameAs(added));
        }
        added.Lable = "Four changed";
        Assert.That(((GetSetEndpointLabel)getAck(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, (ushort)4)).EndpointLabel, Is.EqualTo("Four changed"));

        module.RemoveEndpoint(4);
        added.Lable = "Gone";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(get(generated, uid, ERDM_Parameter.ENDPOINT_LABEL, (ushort)4).NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
            Assert.That(get(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, (ushort)4).NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
            Assert.That(propertyChangedHandlers(added), Is.Empty, "the module no longer listens to a removed endpoint");
            Assert.That(module.TryGetEndpoint(4, out _), Is.False);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => module.AddEndpoint(new TestEndpoint(0, ERDM_EndpointType.VIRTUAL)));
    }

    [Test]
    public void TestModuleStopsListeningWhenDisposed()
    {
        var uid = new UID(0x7C40, 0x0008);
        var generated = createGenerated(uid, out _, out var endpoints);
        Assert.That(propertyChangedHandlers(endpoints[0]), Is.Not.Empty);
        generated.Dispose();
        Assert.That(endpoints.SelectMany(propertyChangedHandlers), Is.Empty);
        Assert.DoesNotThrow(() => endpoints[0].Lable = "After dispose");
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteSetsAllEndpoints()
    {
        // E1.37-7 6.3 ff.: BROADCAST_ENDPOINT sets all endpoints to the same value
        var uid = new UID(0x7C41, 0x0001);
        using var generated = createGenerated(uid, out _, out var endpoints);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await module.SetIdentifyOfAll(true), Is.True);
            Assert.That(await module.SetUniverseOfAll(12), Is.True);
            Assert.That(await module.SetRDMTrafficOfAll(true), Is.True);
            Assert.That(await module.SetLabelOfAll("All"), Is.True);
            Assert.That(await module.SetTimingOfAll(2), Is.True);
            Assert.That(await module.SetBackgroundDiscoveryOfAll(true), Is.True);
            // E1.37-7 6.9: the device changes no input endpoint, the remote one is not shown with background discovery either
            Assert.That(module.Endpoints.Single(e => e.EndpointId == endpoints[1].EndpointId).BackgroundDiscovery, Is.Not.True);
            Assert.That(await module.SetDiscoveryStateOfAll(ERDM_DiscoveryState.NOT_ACTIVE), Is.True);
            Assert.That(await module.SetModeOfAll(ERDM_EndpointMode.DISABLED), Is.True);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpoints.Select(e => e.Identify), Is.All.True);
            Assert.That(endpoints.Select(e => e.Universe), Is.All.EqualTo(12));
            Assert.That(endpoints.Select(e => e.Lable), Is.All.EqualTo("All"));
            Assert.That(endpoints.Select(e => e.Timing), Is.All.EqualTo(2));
            Assert.That(endpoints.Select(e => e.Mode), Is.All.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(endpoints[1].BackgroundDiscovery, Is.Null, "an input endpoint has no background discovery");
            Assert.That(module.Endpoints.Select(e => e.Universe), Is.All.EqualTo(12));
            Assert.That(module.Endpoints.Select(e => e.Lable), Is.All.EqualTo("All"));
        }
        Assert.That(await module.SetTimingOfAll(9), Is.False, "out of range");
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteReadsAnAddedEndpointAndTheDiscoveryCount()
    {
        var uid = new UID(0x7C42, 0x0001);
        using var generated = createGenerated(uid, out var generatedModule, out var endpoints);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3 && endpoint(module, 1).DiscoveryState.HasValue);

        generatedModule.AddEndpoint(new TestEndpoint(4, ERDM_EndpointType.VIRTUAL, "Four") { Universe = 44 });
        await Wait.UntilAsync(() => module.TryGetEndpoint(4, out var ep) && ep.Lable == "Four" && ep.Universe == 44, 20000);
        Assert.That(module.TryGetEndpoint(4, out var added), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(added!.Lable, Is.EqualTo("Four"));
            Assert.That(added.Universe, Is.EqualTo(44));
        }

        endpoints[0].AddResponderPublic(RESPONDER_C);
        var ep1 = endpoint(module, 1);
        await Wait.UntilAsync(() => ep1.Responders.Count == 3, 20000);
        Assert.That(await ep1.SetDiscoveryState(ERDM_DiscoveryState.FULL), Is.True);
        await Wait.UntilAsync(() => ep1.DiscoveryState == ERDM_DiscoveryState.NOT_ACTIVE && ep1.DiscoveryStateCount == 3, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ep1.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(ep1.DiscoveryStateCount, Is.EqualTo(3));
        }
    }

    private static IEnumerable<Delegate> propertyChangedHandlers(Endpoint endpoint)
    {
        var field = typeof(Endpoint).GetField(nameof(Endpoint.PropertyChanged), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (field?.GetValue(endpoint) as Delegate)?.GetInvocationList() ?? Array.Empty<Delegate>();
    }

    #endregion

    #region Helpers

    private static Dictionary<byte, string> specPolicies() => new()
    {
        { 0, "Status Type None" },
        { 1, "Status Type Advisory and higher" },
        { 2, "Status Type Warning and higher" },
        { 3, "Status Type Error" },
    };

    private static Dictionary<byte, string> timings() => new()
    {
        { 1, "Fast" },
        { 2, "Slow" },
    };

    internal static TestEndpoint[] createEndpoints()
    {
        var output = new TestEndpoint(1, ERDM_EndpointType.PHYSICAL, "Output 1")
        {
            Mode = ERDM_EndpointMode.OUTPUT,
            Universe = 10,
            Identify = false,
            RDMTraffic = true,
            DiscoveryStateCount = 2,
            DiscoveryState = ERDM_DiscoveryState.NOT_ACTIVE,
            BackgroundDiscovery = true,
            Timing = 1,
        };
        output.AddResponderPublic(RESPONDER_A);
        output.AddResponderPublic(RESPONDER_B);
        var input = new TestEndpoint(2, ERDM_EndpointType.PHYSICAL, "Input 2")
        {
            Mode = ERDM_EndpointMode.INPUT,
            Universe = 10,
            Identify = false,
            RDMTraffic = false,
            Timing = 2,
        };
        var bare = new TestEndpoint(3, ERDM_EndpointType.VIRTUAL);
        return new[] { output, input, bare };
    }

    internal static MockGeneratedDevice1 createGenerated(UID uid, out EndpointsModule module, out TestEndpoint[] endpoints, byte policy = 1)
    {
        endpoints = createEndpoints();
        module = new EndpointsModule(policy, specPolicies(), timings(), endpoints);
        return new MockGeneratedDevice1(uid, new IModule[] { module });
    }

    private static RemoteEndpoint endpoint(EndpointsModule module, ushort id)
        => (RemoteEndpoint)module.Endpoints.Single(e => e.EndpointId == id);

    internal static RDMMessage request(UID uid, ERDM_Parameter parameter, ERDM_Command command, byte[] data)
        => new RDMMessage()
        {
            Command = command,
            DestUID = uid,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };

    internal static RDMMessage get(MockGeneratedDevice1 device, UID uid, ERDM_Parameter parameter, object? index = null)
    {
        var data = index is null ? Array.Empty<byte>() : PayloadTestTools.GetRequestData(parameter, index);
        var response = device.ProcessRequestMessage_Internal(request(uid, parameter, ERDM_Command.GET_COMMAND, data));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Command, Is.EqualTo(ERDM_Command.GET_COMMAND_RESPONSE));
        Assert.That(response.Parameter, Is.EqualTo(parameter));
        return response;
    }

    internal static object getAck(MockGeneratedDevice1 device, UID uid, ERDM_Parameter parameter, object index)
    {
        var response = get(device, uid, parameter, index);
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), $"{parameter} {index}: {response.NackReason}");
        return response.Value;
    }

    internal static RDMMessage set(MockGeneratedDevice1 device, UID uid, ERDM_Parameter parameter, object value)
    {
        var response = device.ProcessRequestMessage_Internal(request(uid, parameter, ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(parameter, value)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
        Assert.That(response.Parameter, Is.EqualTo(parameter));
        return response;
    }

    internal static void setAck(MockGeneratedDevice1 device, UID uid, ERDM_Parameter parameter, object value)
    {
        var response = set(device, uid, parameter, value);
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), $"{parameter} {value}: {response.NackReason}");
    }

    internal sealed class TestEndpoint : Endpoint
    {
        public TestEndpoint(ushort endpointId, ERDM_EndpointType type) : base(endpointId, type)
        {
        }
        public TestEndpoint(ushort endpointId, ERDM_EndpointType type, string label) : base(endpointId, type, label)
        {
        }
        public void AddResponderPublic(UID uid) => AddResponder(uid);
        public void RemoveResponderPublic(UID uid) => RemoveResponder(uid);
        public void SetBinding(UID uid, ushort controlField, UID bindingUid) => SetBindingControlField(uid, controlField, bindingUid);
        public void RemoveBinding(UID uid) => RemoveBindingControlField(uid);
    }

    #endregion
}
