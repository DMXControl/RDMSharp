using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Text;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// Requirements of E1.37-2 the <see cref="DnsModule"/> once did not meet.
/// </summary>
public class TestDnsModuleKnownBugs
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B40, 0x0002);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>
    /// E1.37-2 4.11: without a default route both fields are NO_DEFAULT_ROUTE (0); a gateway as default route has the Interface
    /// Identifier NO_DEFAULT_ROUTE. GET has to answer both with ACK.
    /// </summary>
    [Test]
    public async Task TestGetDefaultRoute_NoDefaultRouteInterface()
    {
        var uid = new UID(0x7B48, 0x0001);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { new DnsModule("fixture-1") });
        await Wait.UntilAsync(() => generated.IsInitialized);

        var response = generated.ProcessRequestMessage_Internal(createRequest(uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.IPV4_DEFAULT_ROUTE));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "no default route");
            Assert.That(response.Value, Is.EqualTo(new GetSetIPv4DefaultRoute(0, IPv4Address.Empty)));
        }

        var gateway = new GetSetIPv4DefaultRoute(0, new IPv4Address("10.0.0.1"));
        var set = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.IPV4_DEFAULT_ROUTE);
        // the define refuses the Interface Identifier 0, so the bytes are given here: NO_DEFAULT_ROUTE, 10.0.0.1
        set.ParameterData = new byte[] { 0, 0, 0, 0, 10, 0, 0, 1 };
        response = generated.ProcessRequestMessage_Internal(set);
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "a gateway as default route");

        response = generated.ProcessRequestMessage_Internal(createRequest(uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.IPV4_DEFAULT_ROUTE));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Value, Is.EqualTo(gateway));
        }
    }

    /// <summary>
    /// E1.37-2 4.14: a domain name conforms to the DNS rules (ASCII, internationalized names encoded with Punycode). A SET with other
    /// bytes is refused and changes nothing.
    /// </summary>
    [Test]
    public async Task TestSetDomainName_NonAsciiIsRefused()
    {
        var uid = new UID(0x7B49, 0x0001);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { new DnsModule("fixture-1", "stage.local") });
        await Wait.UntilAsync(() => generated.IsInitialized);
        var dns = generated.Modules.OfType<DnsModule>().Single();

        // the parser would not build a string with these bytes, so they are given here
        var request = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.DNS_DOMAIN_NAME);
        request.ParameterData = Encoding.UTF8.GetBytes("bühne.example");
        var response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.AnyOf(ERDM_NackReason.DATA_OUT_OF_RANGE, ERDM_NackReason.FORMAT_ERROR));
            Assert.That(dns.DomainName, Is.EqualTo("stage.local"), "nothing changed");
        }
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
}
