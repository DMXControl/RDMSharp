using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Text;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// The name resolution and the route of E1.37-2: IPV4_DEFAULT_ROUTE, DNS_IPV4_NAME_SERVER (index 0 to 2), DNS_HOSTNAME, DNS_DOMAIN_NAME.
/// - Three name servers, the ones not given are 0.0.0.0 (not configured).
/// - A hostname that is no valid label and a name server index above 2 are answered with DATA_OUT_OF_RANGE (or FORMAT_ERROR, when the
///   define already rejects it) and change nothing.
/// - A remote device learns the values and sets them; a SET of one name server changes only that one in its cache.
/// </summary>
public class TestDnsModule
{
    private DnsMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.DNS_HOSTNAME, 333);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.DNS_HOSTNAME, 555);

    private static readonly IPv4Address NAME_SERVER_0 = new IPv4Address("192.168.1.1");
    private static readonly IPv4Address NAME_SERVER_1 = new IPv4Address("1.1.1.1");
    private static readonly GetSetIPv4DefaultRoute ROUTE = new GetSetIPv4DefaultRoute(1, new IPv4Address("192.168.1.254"));

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new DnsMockDevice(DEVCIE_UID, new DnsModule("fixture-1", "stage.local", ROUTE, NAME_SERVER_0, NAME_SERVER_1));
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    private DnsModule dns => generated!.Modules.OfType<DnsModule>().Single();

    [Test]
    public void TestDisplayName()
    {
        Assert.That(dns.DisplayName, Is.EqualTo("DNS / Default Route"));
    }

    [Test, DependsOnTest(nameof(TestDisplayName))]
    public void TestGet()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(get(ERDM_Parameter.DNS_HOSTNAME).Value, Is.EqualTo("fixture-1"));
            Assert.That(get(ERDM_Parameter.DNS_DOMAIN_NAME).Value, Is.EqualTo("stage.local"));
            Assert.That(get(ERDM_Parameter.IPV4_DEFAULT_ROUTE).Value, Is.EqualTo(ROUTE));
            Assert.That(get(ERDM_Parameter.DNS_IPV4_NAME_SERVER, (byte)0).Value, Is.EqualTo(new GetSetIPv4NameServer(0, NAME_SERVER_0)));
            Assert.That(get(ERDM_Parameter.DNS_IPV4_NAME_SERVER, (byte)1).Value, Is.EqualTo(new GetSetIPv4NameServer(1, NAME_SERVER_1)));
            Assert.That(get(ERDM_Parameter.DNS_IPV4_NAME_SERVER, (byte)2).Value, Is.EqualTo(new GetSetIPv4NameServer(2, IPv4Address.Empty)), "not configured");

            Assert.That(dns.Hostname, Is.EqualTo("fixture-1"));
            Assert.That(dns.DomainName, Is.EqualTo("stage.local"));
            Assert.That(dns.DefaultRoute, Is.EqualTo(ROUTE));
            Assert.That(dns.NameServers, Is.EquivalentTo(new Dictionary<byte, IPv4Address> { { 0, NAME_SERVER_0 }, { 1, NAME_SERVER_1 }, { 2, IPv4Address.Empty } }));
        }
    }

    [Test, DependsOnTest(nameof(TestGet))]
    public void TestSetHostname()
    {
        assertAck(set(ERDM_Parameter.DNS_HOSTNAME, "spot-02"));
        Assert.That(dns.Hostname, Is.EqualTo("spot-02"));
        Assert.That(get(ERDM_Parameter.DNS_HOSTNAME).Value, Is.EqualTo("spot-02"));

        // a label must not start with '-': the define of the parser would not build it, so the bytes are given here
        var request = createRequest(ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_HOSTNAME);
        request.ParameterData = Encoding.ASCII.GetBytes("-spot");
        assertNack(generated!.ProcessRequestMessage_Internal(request));
        Assert.That(dns.Hostname, Is.EqualTo("spot-02"), "an invalid hostname changes nothing");
    }

    [Test, DependsOnTest(nameof(TestGet))]
    public void TestSetDomainName()
    {
        assertAck(set(ERDM_Parameter.DNS_DOMAIN_NAME, "venue.example"));
        Assert.That(dns.DomainName, Is.EqualTo("venue.example"));
        Assert.That(get(ERDM_Parameter.DNS_DOMAIN_NAME).Value, Is.EqualTo("venue.example"));
    }

    [Test, DependsOnTest(nameof(TestGet))]
    public void TestSetDefaultRoute()
    {
        var route = new GetSetIPv4DefaultRoute(2, new IPv4Address("10.0.0.1"));
        assertAck(set(ERDM_Parameter.IPV4_DEFAULT_ROUTE, route));
        Assert.That(dns.DefaultRoute, Is.EqualTo(route));
        Assert.That(get(ERDM_Parameter.IPV4_DEFAULT_ROUTE).Value, Is.EqualTo(route));
    }

    [Test, DependsOnTest(nameof(TestGet))]
    public void TestSetNameServer()
    {
        var address = new IPv4Address("8.8.8.8");
        assertAck(set(ERDM_Parameter.DNS_IPV4_NAME_SERVER, new GetSetIPv4NameServer(2, address)));
        Assert.That(dns.NameServers[2], Is.EqualTo(address));
        Assert.That(dns.NameServers[0], Is.EqualTo(NAME_SERVER_0), "the others stay");
        Assert.That(get(ERDM_Parameter.DNS_IPV4_NAME_SERVER, (byte)2).Value, Is.EqualTo(new GetSetIPv4NameServer(2, address)));

        // index 3 is outside the range of the define: the parser would not build it, so the bytes are given here
        var request = createRequest(ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_IPV4_NAME_SERVER);
        request.ParameterData = new byte[] { 3, 9, 9, 9, 9 };
        assertNack(generated!.ProcessRequestMessage_Internal(request));
        Assert.That(dns.NameServers.Keys, Is.EquivalentTo(new byte[] { 0, 1, 2 }));
    }

    [Test]
    public void TestInvalidInitialValues_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DnsModule("-host"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DnsModule(new string('a', 64)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DnsModule("host", new string('a', 232)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DnsModule("host", "", null, NAME_SERVER_0, NAME_SERVER_0, NAME_SERVER_0, NAME_SERVER_0));
    }

    [Test, Retry(3), DependsOnTest(nameof(TestSetNameServer))]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var module = mockDevice.Modules.OfType<DnsModule>().Single();
        await Wait.UntilAsync(() => module.Hostname is not null && module.DomainName is not null && module.DefaultRoute is not null && module.NameServers.Count == 3);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Hostname, Is.EqualTo("fixture-1"));
            Assert.That(module.DomainName, Is.EqualTo("stage.local"));
            Assert.That(module.DefaultRoute, Is.EqualTo(ROUTE));
            Assert.That(module.NameServers[0], Is.EqualTo(NAME_SERVER_0));
            Assert.That(module.NameServers[1], Is.EqualTo(NAME_SERVER_1));
            Assert.That(module.NameServers[2], Is.EqualTo(IPv4Address.Empty));
        }

        var address = new IPv4Address("9.9.9.9");
        Assert.That(await module.SetNameServer(1, address), Is.True);
        Assert.That(await module.SetHostname("spot-03"), Is.True);
        await Wait.UntilAsync(() => module.NameServers.GetValueOrDefault((byte)1) == address && dns.NameServers[1] == address
            && module.Hostname == "spot-03" && dns.Hostname == "spot-03");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dns.NameServers[1], Is.EqualTo(address));
            Assert.That(module.NameServers[1], Is.EqualTo(address));
            Assert.That(module.NameServers, Has.Count.EqualTo(3), "a SET of one name server changes only that one");
            Assert.That(module.NameServers[0], Is.EqualTo(NAME_SERVER_0));
            Assert.That(dns.Hostname, Is.EqualTo("spot-03"));
            Assert.That(module.Hostname, Is.EqualTo("spot-03"));
        }
    }

    private RDMMessage get(ERDM_Parameter parameter, object? index = null)
    {
        var request = createRequest(ERDM_Command.GET_COMMAND, parameter);
        if (index is not null)
            request.ParameterData = PayloadTestTools.GetRequestData(parameter, index);
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        return response;
    }
    private RDMMessage? set(ERDM_Parameter parameter, object value)
    {
        var request = createRequest(ERDM_Command.SET_COMMAND, parameter);
        request.ParameterData = PayloadTestTools.SetRequestData(parameter, value);
        return generated!.ProcessRequestMessage_Internal(request);
    }
    private static RDMMessage createRequest(ERDM_Command command, ERDM_Parameter parameter)
    {
        return new RDMMessage()
        {
            Command = command,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
        };
    }
    private static void assertAck(RDMMessage? response)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));
        }
    }
    private static void assertNack(RDMMessage? response)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.AnyOf(ERDM_NackReason.DATA_OUT_OF_RANGE, ERDM_NackReason.FORMAT_ERROR));
        }
    }

    class DnsMockDevice : MockGeneratedDevice1
    {
        public DnsMockDevice(UID uid, DnsModule module) : base(uid, new IModule[] { module })
        {
        }
    }
}
