using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using static RDMSharpTests.RDM.Devices.Modules.TestEndpointsModuleCoverage;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// What E1.37-7 requires of the endpoint parameters and the endpoint model, where the implementation once did not do it.
/// </summary>
public class TestEndpointsModuleKnownBugs
{
    private static readonly UID RESPONDER_A = new UID(0x4142, 0x00000001);
    private static readonly UID RESPONDER_B = new UID(0x4142, 0x00000002);
    private static readonly UID RESPONDER_UNKNOWN = new UID(0x4142, 0x000000FF);
    private const ushort BROADCAST_ENDPOINT = 0xFFFF;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    #region Endpoint model

    [Test]
    public void TestEndpointEqualsObject()
    {
        var a = new TestEndpoint(5, ERDM_EndpointType.VIRTUAL, "Five");
        var b = new TestEndpoint(5, ERDM_EndpointType.VIRTUAL, "Five");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(a.Equals((object)b), Is.True);
            Assert.That(a.Equals((object)"Five"), Is.False);
        }
    }

    #endregion

    #region Generated device (responder)

    [Test]
    public void TestSetOfAnUnknownEndpointIsEndpointNumberInvalid()
    {
        var uid = new UID(0x7B20, 0x0001);
        using var generated = createGenerated(uid, out _, out _);
        foreach (var (parameter, value) in new (ERDM_Parameter, object)[] {
            (ERDM_Parameter.IDENTIFY_ENDPOINT, new GetSetIdentifyEndpoint(99, true)),
            (ERDM_Parameter.ENDPOINT_TO_UNIVERSE, new GetSetEndpointToUniverse(99, 1)),
            (ERDM_Parameter.ENDPOINT_MODE, new GetSetEndpointMode(99, ERDM_EndpointMode.OUTPUT)),
            (ERDM_Parameter.ENDPOINT_LABEL, new GetSetEndpointLabel(99, "Nobody")),
            (ERDM_Parameter.RDM_TRAFFIC_ENABLE, new GetSetEndpointRDMTrafficEnable(99, true)),
            (ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(99, ERDM_DiscoveryState.FULL)),
            (ERDM_Parameter.BACKGROUND_DISCOVERY, new GetSetEndpointBackgroundDiscovery(99, true)),
            (ERDM_Parameter.ENDPOINT_TIMING, new SetEndpointTimingRequest(99, 1)) })
        {
            var response = set(generated, uid, parameter, value);
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID), parameter.ToString());
        }
    }

    [Test]
    public void TestGetOfAnUnknownEndpointIsEndpointNumberInvalid()
    {
        var uid = new UID(0x7B20, 0x0002);
        using var generated = createGenerated(uid, out _, out _);
        foreach (var parameter in new[] {
            ERDM_Parameter.IDENTIFY_ENDPOINT, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, ERDM_Parameter.ENDPOINT_MODE, ERDM_Parameter.ENDPOINT_LABEL,
            ERDM_Parameter.RDM_TRAFFIC_ENABLE, ERDM_Parameter.DISCOVERY_STATE, ERDM_Parameter.BACKGROUND_DISCOVERY, ERDM_Parameter.ENDPOINT_TIMING,
            ERDM_Parameter.ENDPOINT_RESPONDERS, ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE })
        {
            var response = get(generated, uid, parameter, (ushort)99);
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID), parameter.ToString());
        }
    }

    [Test]
    public void TestBindingControlFieldsOfAnUnknownEndpointIsEndpointNumberInvalid()
    {
        var uid = new UID(0x7B20, 0x0003);
        using var generated = createGenerated(uid, out _, out _);
        var response = get(generated, uid, ERDM_Parameter.BINDING_CONTROL_FIELDS, new GetBindingAndControlFieldsRequest(99, RESPONDER_A));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
    }

    [Test]
    public void TestBindingControlFieldsOfAnUnknownResponderIsUnknownUid()
    {
        // E1.37-7 6.14: a UID that does not exist for that endpoint is answered with NR_UNKNOWN_UID
        var uid = new UID(0x7B20, 0x0004);
        using var generated = createGenerated(uid, out _, out _);
        var response = get(generated, uid, ERDM_Parameter.BINDING_CONTROL_FIELDS, new GetBindingAndControlFieldsRequest(1, RESPONDER_UNKNOWN));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.UNKNOWN_UID));
    }

    [Test]
    public void TestBroadcastEndpointSetsAllEndpoints()
    {
        // E1.37-7 6.3 ff.: BROADCAST_ENDPOINT in a SET sets all endpoints to the same value
        var uid = new UID(0x7B20, 0x0005);
        using var generated = createGenerated(uid, out _, out var endpoints);
        var response = set(generated, uid, ERDM_Parameter.IDENTIFY_ENDPOINT, new GetSetIdentifyEndpoint(BROADCAST_ENDPOINT, true));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(endpoints.Select(e => e.Identify), Is.All.True);
    }

    [Test]
    public void TestUnpatchedUniverseIsAnswered()
    {
        // E1.37-7 6.4: an unpatched endpoint has the Universe Number 0x0000, set and answered
        var uid = new UID(0x7B20, 0x0006);
        using var generated = createGenerated(uid, out _, out var endpoints);
        setAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, new GetSetEndpointToUniverse(1, 0));
        Assert.That(endpoints[0].Universe, Is.Zero);
        var universe = (GetSetEndpointToUniverse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, (ushort)1);
        Assert.That(universe.Universe, Is.Zero);
    }

    [Test]
    public void TestCompositeUniverseCanNotBeSet()
    {
        // E1.37-7 6.4: a SET with 0xFFFF (Composite Universe) or above 63999 is answered with NR_DATA_OUT_OF_RANGE.
        // Raw bytes: the parser refuses the value already.
        var uid = new UID(0x7B20, 0x0007);
        using var generated = createGenerated(uid, out _, out var endpoints);
        foreach (var universe in new ushort[] { 0xFFFF, 64000 })
        {
            var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.ENDPOINT_TO_UNIVERSE, ERDM_Command.SET_COMMAND,
                new byte[] { 0x00, 0x01, (byte)(universe >> 8), (byte)universe }));
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), universe.ToString());
        }
        Assert.That(endpoints[0].Universe, Is.EqualTo(10));
    }

    [Test]
    public void TestDiscoveryStateIncompleteCanNotBeSet()
    {
        // E1.37-7 6.8: a SET with an invalid Discovery State such as DISCOVERY_INCOMPLETE is answered with NR_ACTION_NOT_SUPPORTED
        var uid = new UID(0x7B20, 0x0008);
        using var generated = createGenerated(uid, out _, out var endpoints);
        // raw bytes: the parser refuses DISCOVERY_INCOMPLETE in a SET already
        var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.DISCOVERY_STATE, ERDM_Command.SET_COMMAND,
            new byte[] { 0x00, 0x01, (byte)ERDM_DiscoveryState.INCOMPLETE }));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.ACTION_NOT_SUPPORTED));
        Assert.That(endpoints[0].DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
    }

    [Test]
    public void TestDiscoveryOnAnInputEndpointIsInvalidEndpointMode()
    {
        // E1.37-7 6.8 and 6.9: an endpoint in Input Mode answers NR_INVALID_ENDPOINT_MODE
        var uid = new UID(0x7B20, 0x0009);
        using var generated = createGenerated(uid, out _, out _);
        var response = set(generated, uid, ERDM_Parameter.DISCOVERY_STATE, new SetDiscoveryStateRequest(2, ERDM_DiscoveryState.FULL));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.INVALID_ENDPOINT_MODE), "DISCOVERY_STATE");
        response = set(generated, uid, ERDM_Parameter.BACKGROUND_DISCOVERY, new GetSetEndpointBackgroundDiscovery(2, true));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.INVALID_ENDPOINT_MODE), "BACKGROUND_DISCOVERY");
    }

    [Test]
    public void TestTimingSettingOutOfRangeIsRefused()
    {
        // E1.37-7 6.10: the settings are numbered from 1 to the number of settings (2 here).
        // Raw bytes: the parser refuses the setting 0 already.
        var uid = new UID(0x7B20, 0x000A);
        using var generated = createGenerated(uid, out _, out var endpoints);
        foreach (var timing in new byte[] { 0, 3 })
        {
            var response = generated.ProcessRequestMessage_Internal(request(uid, ERDM_Parameter.ENDPOINT_TIMING, ERDM_Command.SET_COMMAND,
                new byte[] { 0x00, 0x01, timing }));
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), timing.ToString());
        }
        Assert.That(endpoints[0].Timing, Is.EqualTo(1));
    }

    [Test]
    public void TestTimingChangeKeepsTheOtherAnswers()
    {
        var uid = new UID(0x7B20, 0x000B);
        using var generated = createGenerated(uid, out _, out var endpoints);
        endpoints[0].Timing = 2;

        var timing1 = (GetEndpointTimingResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TIMING, (ushort)1);
        var timing2 = (GetEndpointTimingResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TIMING, (ushort)2);
        var description = (GetEndpointTimingDescriptionResponse)getAck(generated, uid, ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION, (byte)1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That((timing1.TimingId, timing1.Timings), Is.EqualTo(((byte)2, (byte)2)));
            Assert.That(timing2.TimingId, Is.EqualTo(2));
            Assert.That(description.Description, Is.EqualTo("Fast"));
        }
    }

    #endregion

    #region Remote device (controller)

    [Test, MaxTime(90000)]
    public async Task TestRemoteKnowsTheDescriptions()
    {
        // E1.37-7 6.11 and 7.2: the controller reads the text of every timing setting and every policy (numbered from 0)
        var uid = new UID(0x7B30, 0x0001);
        using var generated = createGenerated(uid, out _, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.TimingDescriptions.Count == 2 && module.BackgroundQueuedStatusPolicyDescriptions.Count == 4);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.TimingDescriptions, Is.EquivalentTo(new Dictionary<byte, string> { { 1, "Fast" }, { 2, "Slow" } }));
            Assert.That(module.BackgroundQueuedStatusPolicyDescriptions, Is.EquivalentTo(new Dictionary<byte, string> {
                { 0, "Status Type None" }, { 1, "Status Type Advisory and higher" }, { 2, "Status Type Warning and higher" }, { 3, "Status Type Error" } }));
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteFollowsThePolicyOfTheDevice()
    {
        var uid = new UID(0x7B31, 0x0001);
        using var generated = createGenerated(uid, out var generatedModule, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        var changed = false;
        module.PropertyChanged += (_, e) => changed |= e.PropertyName == nameof(EndpointsModule.BackgroundQueuedStatusPolicy);

        generatedModule.BackgroundQueuedStatusPolicy = 3;
        await Wait.UntilAsync(() => changed, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.BackgroundQueuedStatusPolicy, Is.EqualTo(3));
            Assert.That(changed, Is.True);
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteFollowsARemovedEndpoint()
    {
        // E1.37-7 6.1: the list holds the endpoints that exist on the device
        var uid = new UID(0x7B32, 0x0001);
        using var generated = createGenerated(uid, out var generatedModule, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Count == 3);

        generatedModule.RemoveEndpoint(3);
        await Wait.UntilAsync(() => module.ListChanged == 1 && module.Endpoints.Count == 2, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.ListChanged, Is.EqualTo(1));
            Assert.That(module.Endpoints.Select(e => e.EndpointId), Is.EquivalentTo(new ushort[] { 1, 2 }));
        }
    }

    [Test, MaxTime(90000)]
    public async Task TestRemoteKnowsTheDiscoveredDeviceCount()
    {
        // E1.37-7 6.8: the answer holds the number of responders found by the discovery
        var uid = new UID(0x7B33, 0x0001);
        using var generated = createGenerated(uid, out _, out _);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        var module = remote.Modules.OfType<EndpointsModule>().Single();
        await Wait.UntilAsync(() => module.Endpoints.Any(e => e.EndpointId == 1 && e.DiscoveryStateCount == 2));
        Assert.That(module.Endpoints.Single(e => e.EndpointId == 1).DiscoveryStateCount, Is.EqualTo(2));
    }

    #endregion
}
