using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Net;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The RDMnet Scopes of E1.33 (COMPONENT_SCOPE): one slot per Scope with an optional static Broker.
/// - A slot that does not exist is answered with DATA_OUT_OF_RANGE, also in a SET, and nothing changes.
/// - A remote device learns the Scope of slot 1 and sets it, with and without a static Broker.
/// </summary>
public class TestComponentScopeModule
{
    private ScopeMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.COMPONENT_SCOPE, 333);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.COMPONENT_SCOPE, 555);
    private static readonly GetSetComponentScope SLOT_1 = new GetSetComponentScope(1, "stage-left", IPAddress.Parse("10.0.0.5"), 8888);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new ScopeMockDevice(DEVCIE_UID, new ComponentScopeModule(SLOT_1));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private ComponentScopeModule scopes => generated!.Modules.OfType<ComponentScopeModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(scopes.DisplayName, Is.EqualTo("Component Scope"));
    }

    [Test]
    public void TestDefaultScope()
    {
        using var device = new ScopeMockDevice(new UID(DEVCIE_UID.ManufacturerID, 556), new ComponentScopeModule());
        var module = device.Modules.OfType<ComponentScopeModule>().Single();
        Assert.That(module.Scopes.Keys, Is.EquivalentTo(new ushort[] { 1 }));
        Assert.That(module.FirstScope!.ScopeString, Is.EqualTo("default"));
        Assert.That(module.FirstScope.StaticConfigType, Is.EqualTo(ERDM_StaticConfig.NO));
    }

    [Test]
    public void TestGet()
    {
        var response = request(ERDM_Command.GET_COMMAND, PayloadTestTools.GetRequestData(ERDM_Parameter.COMPONENT_SCOPE, (ushort)1));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(SLOT_1));
        Assert.That(scopes.FirstScope, Is.EqualTo(SLOT_1));
        Assert.That(scopes.FirstScope!.StaticBroker, Is.EqualTo(IPAddress.Parse("10.0.0.5")));

        response = request(ERDM_Command.GET_COMMAND, PayloadTestTools.GetRequestData(ERDM_Parameter.COMPONENT_SCOPE, (ushort)2));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "the device has one slot");
    }

    [Test]
    public void TestSet()
    {
        var changed = new GetSetComponentScope(1, "stage-right", staticBroker: null, staticBrokerPort: 0);
        var response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.COMPONENT_SCOPE, changed));
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(scopes.FirstScope, Is.EqualTo(changed));
        Assert.That(scopes.FirstScope!.StaticBroker, Is.Null, "found over DNS-SD now");

        response = request(ERDM_Command.SET_COMMAND, PayloadTestTools.SetRequestData(ERDM_Parameter.COMPONENT_SCOPE,
            new GetSetComponentScope(3, "elsewhere", staticBroker: null, staticBrokerPort: 0)));
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "no slot 3");
        Assert.That(scopes.Scopes.Keys, Is.EquivalentTo(new ushort[] { 1 }));
    }

    [Test]
    public void TestInvalidInitialValues_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ComponentScopeModule(new GetSetComponentScope(0, "x", staticBroker: null, staticBrokerPort: 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ComponentScopeModule(new GetSetComponentScope(1, "", staticBroker: null, staticBrokerPort: 0)));
        Assert.Throws<ArgumentException>(() => new ComponentScopeModule(SLOT_1, SLOT_1));
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<ComponentScopeModule>().Single();
        await Wait.UntilAsync(() => module.FirstScope is not null);
        Assert.That(module.FirstScope, Is.EqualTo(SLOT_1));

        Assert.That(await module.SetScope(1, "foh", IPAddress.Parse("192.168.1.10"), 5569), Is.True);
        await Wait.UntilAsync(() => scopes.FirstScope?.ScopeString == "foh" && module.FirstScope?.ScopeString == "foh");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(scopes.FirstScope!.StaticBroker, Is.EqualTo(IPAddress.Parse("192.168.1.10")));
            Assert.That(scopes.FirstScope.StaticBrokerPort, Is.EqualTo(5569));
            Assert.That(module.FirstScope!.StaticBrokerPort, Is.EqualTo(5569));
        }

        Assert.That(await module.SetScope(1, "foh"), Is.True);
        await Wait.UntilAsync(() => scopes.FirstScope?.StaticConfigType == ERDM_StaticConfig.NO);
        Assert.That(scopes.FirstScope!.StaticBrokerPort, Is.EqualTo(0), "no static Broker: no port");
    }

    private RDMMessage request(ERDM_Command command, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.COMPONENT_SCOPE,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    class ScopeMockDevice : MockGeneratedDevice1
    {
        public ScopeMockDevice(UID uid, ComponentScopeModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
