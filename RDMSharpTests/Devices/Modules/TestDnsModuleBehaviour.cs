using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Text;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// E1.37-2 4.11 - 4.14 beyond the basic GET/SET of <see cref="TestDnsModule"/>:
/// - an empty domain name removes the domain name (4.14),
/// - a name server index outside 0 to 2 is NACKed with NR_DATA_OUT_OF_RANGE, also for GET (4.12),
/// - Parameter Data the parser can not read is answered with NR_FORMAT_ERROR and changes nothing,
/// - the API of the module on a generated device, on a remote device and without a device.
/// </summary>
public class TestDnsModuleBehaviour
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B40, 0x0001);

    private static readonly IPv4Address NAME_SERVER_0 = new IPv4Address("192.168.1.1");
    private static readonly GetSetIPv4DefaultRoute ROUTE = new GetSetIPv4DefaultRoute(1, new IPv4Address("192.168.1.254"));

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static async Task<MockGeneratedDevice1> createGenerated(UID uid, DnsModule module)
    {
        var generated = new MockGeneratedDevice1(uid, new IModule[] { module });
        await Wait.UntilAsync(() => generated.IsInitialized);
        Assert.That(generated.IsInitialized, Is.True);
        return generated;
    }

    [Test]
    public async Task TestEmptyDomainNameRemovesTheDomain()
    {
        var uid = new UID(0x7B41, 0x0001);
        using var generated = await createGenerated(uid, new DnsModule("fixture-1", "stage.local", ROUTE, NAME_SERVER_0));
        var dns = generated.Modules.OfType<DnsModule>().Single();

        var request = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_DOMAIN_NAME);
        request.ParameterData = Array.Empty<byte>();
        assertAck(generated.ProcessRequestMessage_Internal(request));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dns.DomainName, Is.Empty);
            Assert.That(get(generated, uid, ERDM_Parameter.DNS_DOMAIN_NAME).ParameterData, Is.Empty, "no domain name configured");
        }
    }

    [Test]
    public async Task TestNameServerIndexOutOfRange_GetIsNacked()
    {
        var uid = new UID(0x7B42, 0x0001);
        using var generated = await createGenerated(uid, new DnsModule("fixture-1", "", ROUTE, NAME_SERVER_0));

        // index 3 is outside the range of the define: the parser would not build it, so the byte is given here
        var request = createRequest(uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.DNS_IPV4_NAME_SERVER);
        request.ParameterData = new byte[] { 3 };
        var response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        }
    }

    [Test]
    public async Task TestSetNameServerIndexOutOfRange_IsDataOutOfRange()
    {
        var uid = new UID(0x7B43, 0x0001);
        using var generated = await createGenerated(uid, new DnsModule("fixture-1", "", ROUTE, NAME_SERVER_0));
        var dns = generated.Modules.OfType<DnsModule>().Single();

        // index 3 is outside the range of the define: the parser would not build it, so the bytes are given here
        var request = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_IPV4_NAME_SERVER);
        request.ParameterData = new byte[] { 3, 9, 9, 9, 9 };
        var response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
            Assert.That(dns.NameServers.Keys, Is.EquivalentTo(new byte[] { 0, 1, 2 }), "nothing changed");
        }
    }

    [Test]
    public async Task TestUnreadableParameterData_IsFormatError()
    {
        var uid = new UID(0x7B44, 0x0001);
        using var generated = await createGenerated(uid, new DnsModule("fixture-1", "stage.local", ROUTE, NAME_SERVER_0));
        IParameterIDModule dns = generated.Modules.OfType<DnsModule>().Single();

        // the module itself, without the check of the length the device does before: Parameter Data the parser can not read
        var nameServer = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_IPV4_NAME_SERVER);
        nameServer.ParameterData = new byte[] { 1, 2 };
        var hostname = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_HOSTNAME);
        hostname.ParameterData = Array.Empty<byte>();
        using (Assert.EnterMultipleScope())
        {
            assertNack(dns.HandleRequest(nameServer), ERDM_NackReason.FORMAT_ERROR);
            assertNack(dns.HandleRequest(hostname), ERDM_NackReason.FORMAT_ERROR);
            Assert.That(((DnsModule)dns).NameServers[1], Is.EqualTo(IPv4Address.Empty), "nothing changed");
            Assert.That(((DnsModule)dns).Hostname, Is.EqualTo("fixture-1"));
            Assert.That(((DnsModule)dns).DomainName, Is.EqualTo("stage.local"));
        }

        // the longest domain name (231 characters) fits in one SET
        var longest = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_DOMAIN_NAME);
        longest.ParameterData = PayloadTestTools.SetRequestData(ERDM_Parameter.DNS_DOMAIN_NAME, new string('a', DnsModule.MaxDomainNameLength));
        assertAck(generated.ProcessRequestMessage_Internal(longest));
        Assert.That(((DnsModule)dns).DomainName, Has.Length.EqualTo(DnsModule.MaxDomainNameLength));
    }

    [Test]
    public async Task TestGeneratedApi()
    {
        var uid = new UID(0x7B46, 0x0001);
        using var generated = await createGenerated(uid, new DnsModule("fixture-1", null!, null, null!));
        var dns = generated.Modules.OfType<DnsModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dns.DomainName, Is.Empty, "no domain");
            Assert.That(dns.DefaultRoute, Is.EqualTo(new GetSetIPv4DefaultRoute(0, IPv4Address.Empty)), "no default route");
            Assert.That(dns.NameServers.Values, Is.All.EqualTo(IPv4Address.Empty), "no name server configured");
            Assert.That(dns.NameServers, Has.Count.EqualTo(DnsModule.NameServerCount));
        }

        var changed = new List<string?>();
        dns.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        var route = new GetSetIPv4DefaultRoute(1, new IPv4Address("10.0.0.1"));
        Assert.That(await dns.SetHostname("spot-7"), Is.True);
        Assert.That(await dns.SetDomainName(null!), Is.True);
        Assert.That(await dns.SetDomainName("venue.example"), Is.True);
        Assert.That(await dns.SetDefaultRoute(1, new IPv4Address("10.0.0.1")), Is.True);
        Assert.That(await dns.SetNameServer(2, new IPv4Address("8.8.4.4")), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dns.Hostname, Is.EqualTo("spot-7"));
            Assert.That(dns.DomainName, Is.EqualTo("venue.example"));
            Assert.That(dns.DefaultRoute, Is.EqualTo(route));
            Assert.That(dns.NameServers[2], Is.EqualTo(new IPv4Address("8.8.4.4")));
            Assert.That(get(generated, uid, ERDM_Parameter.DNS_HOSTNAME).Value, Is.EqualTo("spot-7"));
            Assert.That(get(generated, uid, ERDM_Parameter.DNS_DOMAIN_NAME).Value, Is.EqualTo("venue.example"));
            Assert.That(get(generated, uid, ERDM_Parameter.IPV4_DEFAULT_ROUTE).Value, Is.EqualTo(route));
            Assert.That(get(generated, uid, ERDM_Parameter.DNS_IPV4_NAME_SERVER, (byte)2).Value, Is.EqualTo(new GetSetIPv4NameServer(2, new IPv4Address("8.8.4.4"))));
        }
        await Wait.UntilAsync(() => changed.Contains(nameof(DnsModule.Hostname)) && changed.Contains(nameof(DnsModule.DomainName))
            && changed.Contains(nameof(DnsModule.DefaultRoute)) && changed.Contains(nameof(DnsModule.NameServers)));
        Assert.That(changed, Is.SupersetOf(new[] { nameof(DnsModule.Hostname), nameof(DnsModule.DomainName), nameof(DnsModule.DefaultRoute), nameof(DnsModule.NameServers) }));

        using (Assert.EnterMultipleScope())
        {
            await Assert.ThatAsync(async () => await dns.SetHostname("host_name"), Throws.TypeOf<ArgumentOutOfRangeException>());
            await Assert.ThatAsync(async () => await dns.SetHostname(null!), Throws.TypeOf<ArgumentOutOfRangeException>());
            await Assert.ThatAsync(async () => await dns.SetDomainName(new string('a', DnsModule.MaxDomainNameLength + 1)), Throws.TypeOf<ArgumentOutOfRangeException>());
            await Assert.ThatAsync(async () => await dns.SetNameServer(DnsModule.NameServerCount, NAME_SERVER_0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(dns.Hostname, Is.EqualTo("spot-7"), "nothing changed");
        }
    }

    [Test]
    public async Task TestModuleWithoutDevice()
    {
        var dns = new DnsModule("fixture-1");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dns.Hostname, Is.Null, "unknown without a device");
            Assert.That(dns.DomainName, Is.Null);
            Assert.That(dns.DefaultRoute, Is.Null);
            Assert.That(dns.NameServers, Is.Empty);
            Assert.That(dns.IsHandlingParameter(ERDM_Parameter.DNS_HOSTNAME, ERDM_Command.SET_COMMAND), Is.True);
            Assert.That(dns.IsHandlingParameter(ERDM_Parameter.DNS_HOSTNAME, ERDM_Command.GET_COMMAND), Is.False, "a GET is answered from the value");
            Assert.That(dns.IsHandlingParameter(ERDM_Parameter.IPV4_DEFAULT_ROUTE, ERDM_Command.SET_COMMAND), Is.False);
            Assert.That(await dns.SetHostname("spot-8"), Is.False);
            Assert.That(await dns.SetDomainName("venue.example"), Is.False);
            Assert.That(await dns.SetDefaultRoute(1, NAME_SERVER_0), Is.False);
            Assert.That(await dns.SetNameServer(0, NAME_SERVER_0), Is.False);
        }
    }

    [Test]
    public void TestValidation()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(DnsModule.IsValidHostname("a"), Is.True);
            Assert.That(DnsModule.IsValidHostname("spot-1"), Is.True);
            Assert.That(DnsModule.IsValidHostname(new string('a', 63)), Is.True);
            Assert.That(DnsModule.IsValidHostname(""), Is.False, "1 to 63 characters");
            Assert.That(DnsModule.IsValidHostname("spot-"), Is.False, "not '-' at the end");
            Assert.That(DnsModule.IsValidHostname("spot.1"), Is.False, "one label");
            Assert.That(DnsModule.IsValidHostname(null!), Is.False);
            Assert.That(DnsModule.IsValidDomainName(""), Is.True, "empty: no domain name");
            Assert.That(DnsModule.IsValidDomainName(new string('a', 231)), Is.True);
            Assert.That(DnsModule.IsValidDomainName(new string('a', 232)), Is.False);
            Assert.That(DnsModule.IsValidDomainName("bühne.example"), Is.False, "Punycode for international names");
            Assert.That(DnsModule.IsValidDomainName(null!), Is.False);
        }
    }

    [Test, Retry(3), MaxTime(90000)]
    public async Task TestRemoteDevice_SetDomainNameAndDefaultRoute()
    {
        var uid = new UID(0x7B47, 0x0001);
        using var generated = await createGenerated(uid, new DnsModule("fixture-1", "stage.local", ROUTE, NAME_SERVER_0));
        var dns = generated.Modules.OfType<DnsModule>().Single();

        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        var module = remote.Modules.OfType<DnsModule>().Single();
        await Wait.UntilAsync(() => module.DomainName == "stage.local" && module.DefaultRoute is not null);
        Assert.That(module.DefaultRoute, Is.EqualTo(ROUTE));

        var route = new GetSetIPv4DefaultRoute(2, new IPv4Address("10.1.1.1"));
        Assert.That(await module.SetDomainName("venue.example"), Is.True);
        Assert.That(await module.SetDefaultRoute(2, new IPv4Address("10.1.1.1")), Is.True);
        await Wait.UntilAsync(() => dns.DomainName == "venue.example" && Equals(dns.DefaultRoute, route)
            && module.DomainName == "venue.example" && Equals(module.DefaultRoute, route));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dns.DomainName, Is.EqualTo("venue.example"));
            Assert.That(dns.DefaultRoute, Is.EqualTo(route));
            Assert.That(module.DomainName, Is.EqualTo("venue.example"));
            Assert.That(module.DefaultRoute, Is.EqualTo(route));
        }

        Assert.That(await module.SetDomainName(""), Is.True, "an empty domain name removes it");
        await Wait.UntilAsync(() => dns.DomainName == "");
        Assert.That(dns.DomainName, Is.Empty);
        await Assert.ThatAsync(async () => await module.SetHostname("-bad"), Throws.TypeOf<ArgumentOutOfRangeException>());
        await Assert.ThatAsync(async () => await module.SetNameServer(3, NAME_SERVER_0), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    private static RDMMessage get(AbstractMockGeneratedDevice generated, UID uid, ERDM_Parameter parameter, object? index = null)
    {
        var request = createRequest(uid, ERDM_Command.GET_COMMAND, parameter);
        if (index is not null)
            request.ParameterData = PayloadTestTools.GetRequestData(parameter, index);
        var response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        return response;
    }
    private static RDMMessage createRequest(UID uid, ERDM_Command command, ERDM_Parameter parameter)
    {
        return new RDMMessage()
        {
            Command = command,
            DestUID = uid,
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
        }
    }
    private static void assertNack(RDMMessage? response, params ERDM_NackReason[] reasons)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.AnyOf(reasons.Cast<object>().ToArray()));
        }
    }
}
