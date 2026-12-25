using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using static RDMSharpTests.RDM.Devices.Modules.TestInterfaceModuleBehaviour;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// Requirements of E1.37-2 the <see cref="InterfaceModule"/> once did not meet.
/// Only simulated interfaces are used.
/// </summary>
public class TestInterfaceModuleKnownBugs
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B50, 0x0002);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static SimulatedInterface[] interfaces() => new[]
    {
        new SimulatedInterface(1, EARP_HardwareTypes.Ethernet, "Primary", new IPv4Address("2.3.4.5"), 8, new MACAddress("e0:63:da:5a:c4:fb")),
        new SimulatedInterface(5, EARP_HardwareTypes.IEEE802, "Secondary", new IPv4Address("10.0.0.5"), 24, new MACAddress("02:00:00:00:00:05")),
    };

    private static async Task<MockGeneratedDevice1> createGenerated(UID uid, SimulatedInterface[] ifaces)
    {
        var generated = new MockGeneratedDevice1(uid, new IModule[] { new InterfaceModule(ifaces) });
        await Wait.UntilAsync(() => generated.IsInitialized);
        return generated;
    }

    /// <summary>
    /// E1.37-2 4.9 / 4.10: the device renews or releases the lease; when its DHCP client fails the action was not done, the SET must not
    /// be acknowledged (NR_HARDWARE_FAULT).
    /// </summary>
    [Test]
    public async Task TestRenewAndReleaseDhcp_FailureIsNotAcknowledged()
    {
        var uid = new UID(0x7B58, 0x0001);
        var ifaces = interfaces();
        ifaces[0].DHCP = true;
        ifaces[0].SetStaticIP(IPv4Address.Empty, 0);
        ifaces[0].GiveDhcpAddress(new IPv4Address("2.9.9.9"));
        ifaces[0].Fail = true;
        using var generated = await createGenerated(uid, ifaces);

        using (Assert.EnterMultipleScope())
        {
            assertNack(set(generated, uid, ERDM_Parameter.INTERFACE_RENEW_DHCP, 1u), ERDM_NackReason.HARDWARE_FAULT);
            assertNack(set(generated, uid, ERDM_Parameter.INTERFACE_RELEASE_DHCP, 1u), ERDM_NackReason.HARDWARE_FAULT);
        }
    }

    /// <summary>E1.37-2 4.7: the netmask is 0 to 32; a SET with another netmask is a value out of range (E1.20 NR_DATA_OUT_OF_RANGE) and stores nothing.</summary>
    [Test]
    public async Task TestSetStaticAddress_NetmaskAbove32()
    {
        var uid = new UID(0x7B59, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);

        // the payload object refuses a netmask above 32, so the bytes are given here: interface 1, 1.1.1.1, netmask 33
        var request = createRequest(uid, ERDM_Command.SET_COMMAND, ERDM_Parameter.IPV4_STATIC_ADDRESS);
        request.ParameterData = new byte[] { 0, 0, 0, 1, 1, 1, 1, 1, 33 };
        assertNack(generated.ProcessRequestMessage_Internal(request), ERDM_NackReason.DATA_OUT_OF_RANGE);
        var apply = set(generated, uid, ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 1u);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(apply.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "nothing invalid was stored");
            Assert.That(ifaces[0].StaticIP, Is.EqualTo(new IPv4Address("2.3.4.5")));
        }
    }

    /// <summary>
    /// E1.37-2 4.4: GET IPV4_DHCP_MODE returns the configured mode, which may differ from the actual state until
    /// INTERFACE_APPLY_CONFIGURATION; the same holds for IPV4_ZEROCONF_MODE (4.5) and IPV4_STATIC_ADDRESS (4.7).
    /// </summary>
    [Test]
    public async Task TestGetReturnsTheConfiguredValueBeforeApply()
    {
        var uid = new UID(0x7B5A, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);
        var address = new IPv4Address("192.168.10.20");

        assertAck(set(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, new GetSetIPV4_xxx_Mode(1, true)));
        assertAck(set(generated, uid, ERDM_Parameter.IPV4_ZEROCONF_MODE, new GetSetIPV4_xxx_Mode(1, false)));
        assertAck(set(generated, uid, ERDM_Parameter.IPV4_STATIC_ADDRESS, new GetSetIPv4StaticAddress(1, address, 16)));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ifaces[0].DHCP, Is.False, "not applied yet");
            Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, 1u).Enabled, Is.True, "the configured DHCP mode");
            Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_ZEROCONF_MODE, 1u).Enabled, Is.False, "the configured Zeroconf mode");
            var stored = get<GetSetIPv4StaticAddress>(generated, uid, ERDM_Parameter.IPV4_STATIC_ADDRESS, 1u);
            Assert.That((stored.IPAddress, stored.Netmask), Is.EqualTo((address, (byte)16)), "the configured static address");
        }
    }

    /// <summary>
    /// E1.37-2 4.1: the Interface Identifiers are 1 to 0xFFFFFF00 and need not be contiguous; a controller reads INTERFACE_LABEL,
    /// INTERFACE_HARDWARE_ADDRESS_TYPE, IPV4_* of every interface LIST_INTERFACES names.
    /// </summary>
    [Test, MaxTime(120000)]
    public async Task TestRemoteDevice_ReadsEveryInterface()
    {
        var uid = new UID(0x7B5B, 0x0001);
        using var generated = await createGenerated(uid, interfaces());

        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        var module = remote.Modules.OfType<InterfaceModule>().Single();
        await Wait.UntilAsync(() => module.Interfaces.Count == 2 && module.Interfaces.All(i => i.Lable is not null), 30000);
        var remote5 = module.Interfaces.Single(i => i.InterfaceId == 5);
        // the indexed values of an interface come one after the other, the label is only the first of them
        await Wait.UntilAsync(() => remote5.ZeroConf && remote5.CurrentIP == new IPv4Address("10.0.0.5") && remote5.StaticSubnetMask == 24
            && Equals(remote5.MACAddress, new MACAddress("02:00:00:00:00:05")), 30000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote5.Lable, Is.EqualTo("Secondary"));
            Assert.That(remote5.MACAddress, Is.EqualTo(new MACAddress("02:00:00:00:00:05")));
            Assert.That(remote5.CurrentIP, Is.EqualTo(new IPv4Address("10.0.0.5")));
            Assert.That(remote5.StaticSubnetMask, Is.EqualTo(24));
            Assert.That(remote5.ZeroConf, Is.True);
        }
    }

    private static T get<T>(AbstractMockGeneratedDevice generated, UID uid, ERDM_Parameter parameter, uint interfaceId)
    {
        var request = createRequest(uid, ERDM_Command.GET_COMMAND, parameter);
        request.ParameterData = PayloadTestTools.GetRequestData(parameter, interfaceId);
        var response = generated.ProcessRequestMessage_Internal(request);
        assertAck(response);
        Assert.That(response!.Value, Is.InstanceOf<T>());
        return (T)response.Value;
    }
    private static RDMMessage set(AbstractMockGeneratedDevice generated, UID uid, ERDM_Parameter parameter, object value)
    {
        var request = createRequest(uid, ERDM_Command.SET_COMMAND, parameter);
        request.ParameterData = PayloadTestTools.SetRequestData(parameter, value);
        var response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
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
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), response.ToString());
    }
    private static void assertNack(RDMMessage? response, ERDM_NackReason reason)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(reason));
        }
    }
}
