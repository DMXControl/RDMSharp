using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// E1.37-2 4.1 - 4.10 beyond the single steps of <see cref="TestInterfaceModule"/>, with simulated interfaces only (no interface of this
/// computer is touched):
/// - SET IPV4_DHCP_MODE, IPV4_ZEROCONF_MODE and IPV4_STATIC_ADDRESS take effect with INTERFACE_APPLY_CONFIGURATION of that interface only,
/// - a remote device learns every interface with its label, hardware address, addresses and modes, and follows changes,
/// - Parameter Data the parser can not read is answered with NR_FORMAT_ERROR, a failing interface does not take the responder down.
/// </summary>
public class TestInterfaceModuleBehaviour
{
    private static readonly UID CONTROLLER_UID = new UID(0x7B50, 0x0001);

    private static readonly IPv4Address ADDRESS_1 = new IPv4Address("2.3.4.5");
    private static readonly IPv4Address ADDRESS_5 = new IPv4Address("10.0.0.5");
    private static readonly MACAddress MAC_1 = new MACAddress("e0:63:da:5a:c4:fb");
    private static readonly MACAddress MAC_5 = new MACAddress("02:00:00:00:00:05");

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static SimulatedInterface[] interfaces() => new[]
    {
        new SimulatedInterface(1, EARP_HardwareTypes.Ethernet, "Primary", ADDRESS_1, 8, MAC_1),
        new SimulatedInterface(5, EARP_HardwareTypes.IEEE802, "Secondary", ADDRESS_5, 24, MAC_5),
    };

    private static async Task<MockGeneratedDevice1> createGenerated(UID uid, SimulatedInterface[] ifaces)
    {
        var generated = new MockGeneratedDevice1(uid, new IModule[] { new InterfaceModule(ifaces) });
        await Wait.UntilAsync(() => generated.IsInitialized);
        Assert.That(generated.IsInitialized, Is.True);
        return generated;
    }

    [Test]
    public async Task TestListInterfaces_TwoInterfaces()
    {
        var uid = new UID(0x7B51, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);
        var module = generated.Modules.OfType<InterfaceModule>().Single();

        var response = send(generated, uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.LIST_INTERFACES, null);
        assertAck(response);
        var list = response.Value as InterfaceDescriptor[];
        Assert.That(list, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list!.Select(d => d.InterfaceId), Is.EquivalentTo(new uint[] { 1, 5 }));
            Assert.That(list.Single(d => d.InterfaceId == 5).HardwareType, Is.EqualTo(EARP_HardwareTypes.IEEE802));
            Assert.That(module.Interfaces, Has.Count.EqualTo(2));
            Assert.That(get<GetInterfaceNameResponse>(generated, uid, ERDM_Parameter.INTERFACE_LABEL, 5u).Label, Is.EqualTo("Secondary"));
            Assert.That(get<GetHardwareAddressResponse>(generated, uid, ERDM_Parameter.INTERFACE_HARDWARE_ADDRESS_TYPE, 5u).HardwareAddress, Is.EqualTo(MAC_5));
            var current = get<GetIPv4CurrentAddressResponse>(generated, uid, ERDM_Parameter.IPV4_CURRENT_ADDRESS, 5u);
            Assert.That(current.IPAddress, Is.EqualTo(ADDRESS_5));
            Assert.That(current.Netmask, Is.EqualTo(24));
            Assert.That(current.DHCPStatus, Is.EqualTo(ERDM_DHCPStatusMode.INACTIVE));
        }
    }

    /// <summary>E1.37-2 4.4, 4.5, 4.7, 4.8: the settings take effect with INTERFACE_APPLY_CONFIGURATION of the same interface.</summary>
    [Test]
    public async Task TestApplyConfiguration_OnlyTheInterfaceApplied()
    {
        var uid = new UID(0x7B52, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);
        var staticAddress = new IPv4Address("192.168.10.20");

        assertAck(set(generated, uid, ERDM_Parameter.IPV4_ZEROCONF_MODE, new GetSetIPV4_xxx_Mode(1, false)));
        assertAck(set(generated, uid, ERDM_Parameter.IPV4_STATIC_ADDRESS, new GetSetIPv4StaticAddress(1, staticAddress, 16)));
        assertAck(set(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, new GetSetIPV4_xxx_Mode(5, true)));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ifaces[0].ZeroConf, Is.True, "not before INTERFACE_APPLY_CONFIGURATION");
            Assert.That(ifaces[0].StaticIP, Is.EqualTo(ADDRESS_1));
            Assert.That(ifaces[0].CurrentIP, Is.EqualTo(ADDRESS_1));
            Assert.That(ifaces[1].DHCP, Is.False);
        }

        assertAck(set(generated, uid, ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 1u));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ifaces[0].ZeroConf, Is.False);
            Assert.That(ifaces[0].StaticIP, Is.EqualTo(staticAddress));
            Assert.That(ifaces[0].StaticSubnetMask, Is.EqualTo(16));
            Assert.That(ifaces[0].CurrentIP, Is.EqualTo(staticAddress), "DHCP is disabled: the static address is used");
            Assert.That(ifaces[1].DHCP, Is.False, "the other interface is not applied");

            Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_ZEROCONF_MODE, 1u).Enabled, Is.False);
            var stored = get<GetSetIPv4StaticAddress>(generated, uid, ERDM_Parameter.IPV4_STATIC_ADDRESS, 1u);
            Assert.That((stored.IPAddress, stored.Netmask), Is.EqualTo((staticAddress, (byte)16)));
            var current = get<GetIPv4CurrentAddressResponse>(generated, uid, ERDM_Parameter.IPV4_CURRENT_ADDRESS, 1u);
            Assert.That((current.IPAddress, current.Netmask), Is.EqualTo((staticAddress, (byte)16)));
        }

        assertAck(set(generated, uid, ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 5u));
        Assert.That(ifaces[1].DHCP, Is.True);
        Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, 5u).Enabled, Is.True);

        assertAck(set(generated, uid, ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 5u));
        Assert.That(ifaces[1].DHCP, Is.True, "applying again without new settings changes nothing");
    }

    /// <summary>E1.37-2 4.10: RELEASE_DHCP of an interface without an address given by DHCP is NR_ACTION_NOT_SUPPORTED.</summary>
    [Test]
    public async Task TestReleaseDhcp_WithoutDhcpAddress()
    {
        var uid = new UID(0x7B53, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);

        assertNack(set(generated, uid, ERDM_Parameter.INTERFACE_RELEASE_DHCP, 5u), ERDM_NackReason.ACTION_NOT_SUPPORTED);
        Assert.That(ifaces[1].CurrentIP, Is.EqualTo(ADDRESS_5), "the static address stays");
        assertNack(set(generated, uid, ERDM_Parameter.INTERFACE_RELEASE_DHCP, 9u), ERDM_NackReason.DATA_OUT_OF_RANGE);
    }

    [Test]
    public async Task TestUnreadableParameterData_IsFormatError()
    {
        var uid = new UID(0x7B54, 0x0001);
        using var generated = await createGenerated(uid, interfaces());
        IParameterIDModule module = generated.Modules.OfType<InterfaceModule>().Single();

        // the module itself, without the check of the length the device does before: Parameter Data the parser can not read
        foreach (var parameter in new[] { ERDM_Parameter.IPV4_DHCP_MODE, ERDM_Parameter.IPV4_ZEROCONF_MODE, ERDM_Parameter.IPV4_STATIC_ADDRESS,
            ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, ERDM_Parameter.INTERFACE_RENEW_DHCP, ERDM_Parameter.INTERFACE_RELEASE_DHCP })
        {
            var request = createRequest(uid, ERDM_Command.SET_COMMAND, parameter);
            request.ParameterData = new byte[] { 0, 1 };
            assertNack(module.HandleRequest(request), ERDM_NackReason.FORMAT_ERROR);
        }
        Assert.That(module.IsHandlingParameter(ERDM_Parameter.IPV4_DHCP_MODE, ERDM_Command.GET_COMMAND), Is.False, "a GET is answered from the value");
        Assert.That(module.HandleRequest(createRequest(uid, ERDM_Command.GET_COMMAND, ERDM_Parameter.LIST_INTERFACES)), Is.Null);
    }

    /// <summary>
    /// A hardware fault while the configuration is applied is answered with NR_HARDWARE_FAULT; the configuration stays pending and is
    /// taken by the next INTERFACE_APPLY_CONFIGURATION.
    /// </summary>
    [Test]
    public async Task TestHardwareFault()
    {
        var uid = new UID(0x7B55, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);

        assertAck(set(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, new GetSetIPV4_xxx_Mode(1, true)));
        ifaces[0].Fail = true;
        assertNack(set(generated, uid, ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 1u), ERDM_NackReason.HARDWARE_FAULT);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ifaces[0].DHCP, Is.False, "nothing was applied");
            Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, 1u).Enabled, Is.True, "still the configured mode");
        }

        ifaces[0].Fail = false;
        assertAck(set(generated, uid, ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 1u));
        Assert.That(ifaces[0].DHCP, Is.True, "applied with the next INTERFACE_APPLY_CONFIGURATION");
    }

    /// <summary>E1.37-2 4.4, 4.5: SET of DHCP or Zeroconf on an interface without it is NR_ACTION_NOT_SUPPORTED, GET answers disabled.</summary>
    [Test]
    public async Task TestInterfaceWithoutDhcpAndZeroconf()
    {
        var uid = new UID(0x7D00, 0x0001);
        var plain = new SimulatedInterface(3, EARP_HardwareTypes.Ethernet, "Plain", new IPv4Address("10.1.0.3"), 16, MAC_5) { HasDhcpAndZeroconf = false };
        using var generated = await createGenerated(uid, new[] { plain });
        var module = generated.Modules.OfType<InterfaceModule>().Single();

        using (Assert.EnterMultipleScope())
        {
            assertNack(set(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, new GetSetIPV4_xxx_Mode(3, true)), ERDM_NackReason.ACTION_NOT_SUPPORTED);
            assertNack(set(generated, uid, ERDM_Parameter.IPV4_ZEROCONF_MODE, new GetSetIPV4_xxx_Mode(3, true)), ERDM_NackReason.ACTION_NOT_SUPPORTED);
            Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_DHCP_MODE, 3u).Enabled, Is.False);
            Assert.That(get<GetSetIPV4_xxx_Mode>(generated, uid, ERDM_Parameter.IPV4_ZEROCONF_MODE, 3u).Enabled, Is.False, "the interface has Zeroconf set, but can not do it");
            assertNack(set(generated, uid, ERDM_Parameter.INTERFACE_RENEW_DHCP, 3u), ERDM_NackReason.ACTION_NOT_SUPPORTED);
            Assert.That(await module.SetDHCPMode(3, true), Is.False);
            Assert.That(await module.SetZeroConfMode(3, true), Is.False);
        }
    }

    /// <summary>The methods of the module on a generated device do what the SET of a controller does.</summary>
    [Test]
    public async Task TestGeneratedDevice_Methods()
    {
        var uid = new UID(0x7D01, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);
        var module = generated.Modules.OfType<InterfaceModule>().Single();
        var address = new IPv4Address("172.16.0.9");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await module.SetStaticAddress(5, address, 12), Is.True);
            Assert.That(await module.SetZeroConfMode(5, false), Is.True);
            Assert.That(await module.SetDHCPMode(5, true), Is.True);
            Assert.That(await module.SetDHCPMode(9, true), Is.False, "no such interface");
            Assert.That(await module.SetStaticAddress(9, address, 12), Is.False, "no such interface");
            Assert.That(await module.ApplyConfiguration(9), Is.False, "no such interface");
            Assert.That(ifaces[1].StaticIP, Is.EqualTo(ADDRESS_5), "not applied yet");
            Assert.That(get<GetSetIPv4StaticAddress>(generated, uid, ERDM_Parameter.IPV4_STATIC_ADDRESS, 5u).IPAddress, Is.EqualTo(address));
        }
        await Assert.ThatAsync(() => module.SetStaticAddress(5, address, 33), Throws.TypeOf<ArgumentOutOfRangeException>());

        Assert.That(await module.ApplyConfiguration(5), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ifaces[1].StaticIP, Is.EqualTo(address));
            Assert.That(ifaces[1].StaticSubnetMask, Is.EqualTo(12));
            Assert.That(ifaces[1].ZeroConf, Is.False);
            Assert.That(ifaces[1].DHCP, Is.True);
            Assert.That(ifaces[1].CurrentIP, Is.EqualTo(address), "E1.37-2 3.5: the static address wins over DHCP");
            Assert.That(await module.RenewDHCP(5), Is.False, "a static address is configured");
            Assert.That(await module.ReleaseDHCP(5), Is.False, "no address given by DHCP");
        }

        Assert.That(await module.SetStaticAddress(5, IPv4Address.Empty, 0), Is.True);
        Assert.That(await module.ApplyConfiguration(5), Is.True);
        Assert.That(await module.RenewDHCP(5), Is.True);
        Assert.That(ifaces[1].CurrentIP, Is.EqualTo(SimulatedInterface.RENEWED));
        ifaces[1].Fail = true;
        Assert.That(await module.ReleaseDHCP(5), Is.False, "the DHCP client failed");
        ifaces[1].Fail = false;
        Assert.That(await module.ReleaseDHCP(5), Is.True);
        Assert.That(ifaces[1].CurrentIP, Is.EqualTo(IPv4Address.Empty));
    }

    /// <summary>
    /// E1.37-2 3.5: a configured static address is used, also with DHCP enabled; without one DHCP gives the address, without DHCP the
    /// interface has none.
    /// </summary>
    [Test]
    public void TestInterface_StaticAddressWinsOverDhcp()
    {
        var iface = new SimulatedInterface(1, EARP_HardwareTypes.Ethernet, "Primary", ADDRESS_1, 8, MAC_1);
        iface.DHCP = true;
        Assert.That(iface.CurrentIP, Is.EqualTo(ADDRESS_1), "the static address stays with DHCP enabled");

        iface.SetStaticIP(IPv4Address.Empty, 0);
        iface.GiveDhcpAddress(new IPv4Address("2.9.9.9"));
        iface.SetStaticIP(new IPv4Address("10.9.9.9"), 16);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(iface.CurrentIP, Is.EqualTo(new IPv4Address("10.9.9.9")), "a static address replaces the lease");
            Assert.That(iface.CurrentSubnetMask, Is.EqualTo(16));
            Assert.That(iface.CurrentIP_DHCPStatus, Is.EqualTo(ERDM_DHCPStatusMode.INACTIVE));
        }

        iface.SetStaticIP(IPv4Address.Empty, 0);
        Assert.That(iface.CurrentIP, Is.EqualTo(new IPv4Address("10.9.9.9")), "DHCP enabled: the address stays until the DHCP client gives one");
        iface.DHCP = false;
        Assert.That(iface.CurrentIP, Is.EqualTo(IPv4Address.Empty), "neither static nor DHCP: unconfigured");

        var copy = new SimulatedInterface(1, EARP_HardwareTypes.Ethernet, "Primary", ADDRESS_1, 8, MAC_1);
        Assert.That(copy, Is.EqualTo(new SimulatedInterface(1, EARP_HardwareTypes.Ethernet, "Primary", ADDRESS_1, 8, MAC_1)));
        Assert.That(copy.Equals((object)iface), Is.False);
    }

    /// <summary>The module does not follow its interfaces any more once it is disposed.</summary>
    [Test]
    public async Task TestDispose_UnsubscribesTheInterfaces()
    {
        var uid = new UID(0x7D02, 0x0001);
        var ifaces = interfaces();
        var generated = await createGenerated(uid, ifaces);
        var module = generated.Modules.OfType<InterfaceModule>().Single();
        Assert.That(ifaces[0].Subscribers, Is.GreaterThan(0));
        ((IDisposable)module).Dispose();
        Assert.That(ifaces[0].Subscribers, Is.Zero);
        generated.Dispose();
    }

    /// <summary>An interface whose DHCP client fails: the responder still answers and the address stays.</summary>
    [Test]
    public async Task TestFailingDhcpClient_ResponderKeepsWorking()
    {
        var uid = new UID(0x7B56, 0x0001);
        var ifaces = interfaces();
        ifaces[0].Fail = true;
        ifaces[0].DHCP = true;
        ifaces[0].SetStaticIP(IPv4Address.Empty, 0);
        ifaces[0].GiveDhcpAddress(new IPv4Address("2.9.9.9"));
        using var generated = await createGenerated(uid, ifaces);

        Assert.That(set(generated, uid, ERDM_Parameter.INTERFACE_RENEW_DHCP, 1u), Is.Not.Null);
        Assert.That(set(generated, uid, ERDM_Parameter.INTERFACE_RELEASE_DHCP, 1u), Is.Not.Null);
        Assert.That(ifaces[0].CurrentIP, Is.EqualTo(new IPv4Address("2.9.9.9")), "the address stays");

        ifaces[0].Fail = false;
        assertAck(set(generated, uid, ERDM_Parameter.INTERFACE_RELEASE_DHCP, 1u));
        Assert.That(ifaces[0].CurrentIP, Is.EqualTo(IPv4Address.Empty), "released");
        assertAck(set(generated, uid, ERDM_Parameter.INTERFACE_RENEW_DHCP, 1u));
        Assert.That(ifaces[0].CurrentIP, Is.EqualTo(SimulatedInterface.RENEWED), "DHCP enabled, no static address: a new lease");
    }

    [Test, Retry(3), MaxTime(120000)]
    public async Task TestRemoteDevice_LearnsAndFollowsTheInterfaces()
    {
        var uid = new UID(0x7B57, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);

        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        var module = remote.Modules.OfType<InterfaceModule>().Single();
        await Wait.UntilAsync(() => module.Interfaces.Count == 2 && module.Interfaces.Any(i => i.InterfaceId == 1 && i.Lable is not null && i.CurrentIP == ADDRESS_1), 30000);
        Assert.That(module.Interfaces.Select(i => i.InterfaceId), Is.EquivalentTo(new uint[] { 1, 5 }));
        Assert.That(module.Interfaces.Single(i => i.InterfaceId == 5).HardwareType, Is.EqualTo(EARP_HardwareTypes.IEEE802));
        var remote1 = module.Interfaces.Single(i => i.InterfaceId == 1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote1.HardwareType, Is.EqualTo(EARP_HardwareTypes.Ethernet));
            Assert.That(remote1.Lable, Is.EqualTo("Primary"));
            Assert.That(remote1.MACAddress, Is.EqualTo(MAC_1));
            Assert.That(remote1.CurrentIP, Is.EqualTo(ADDRESS_1));
            Assert.That(remote1.CurrentSubnetMask, Is.EqualTo(8));
            Assert.That(remote1.CurrentIP_DHCPStatus, Is.EqualTo(ERDM_DHCPStatusMode.INACTIVE));
            Assert.That(remote1.StaticIP, Is.EqualTo(ADDRESS_1));
            Assert.That(remote1.StaticSubnetMask, Is.EqualTo(8));
            Assert.That(remote1.DHCP, Is.False);
            Assert.That(remote1.ZeroConf, Is.True);
        }

        // the controller configures interface 1 and applies it
        var staticAddress = new IPv4Address("10.0.0.77");
        Assert.That(await remote.SetParameter(ERDM_Parameter.IPV4_STATIC_ADDRESS, new GetSetIPv4StaticAddress(1, staticAddress, 16)), Is.True);
        Assert.That(await remote.SetParameter(ERDM_Parameter.IPV4_ZEROCONF_MODE, new GetSetIPV4_xxx_Mode(1, false)), Is.True);
        Assert.That(await remote.SetParameter(ERDM_Parameter.INTERFACE_APPLY_CONFIGURATION, 1u), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ifaces[0].StaticIP, Is.EqualTo(staticAddress));
            Assert.That(ifaces[0].ZeroConf, Is.False);
        }
        await Wait.UntilAsync(() => remote1.StaticIP == staticAddress && !remote1.ZeroConf, 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote1.StaticIP, Is.EqualTo(staticAddress));
            Assert.That(remote1.StaticSubnetMask, Is.EqualTo(16));
            Assert.That(remote1.ZeroConf, Is.False);
        }

        // the device changes by itself: DHCP gives interface 1 an address
        ifaces[0].DHCP = true;
        ifaces[0].GiveDhcpAddress(new IPv4Address("2.8.8.8"));
        await Wait.UntilAsync(() => remote1.DHCP && remote1.CurrentIP == new IPv4Address("2.8.8.8"), 20000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote1.DHCP, Is.True);
            Assert.That(remote1.CurrentIP, Is.EqualTo(new IPv4Address("2.8.8.8")));
            Assert.That(remote1.CurrentIP_DHCPStatus, Is.EqualTo(ERDM_DHCPStatusMode.ACTIVE));
        }
    }

    /// <summary>A controller configures an interface with the methods of the module of a remote device.</summary>
    [Test, Retry(3), MaxTime(120000)]
    public async Task TestRemoteDevice_Methods()
    {
        var uid = new UID(0x7D03, 0x0001);
        var ifaces = interfaces();
        using var generated = await createGenerated(uid, ifaces);

        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        var module = remote.Modules.OfType<InterfaceModule>().Single();
        await Wait.UntilAsync(() => module.Interfaces.Any(i => i.InterfaceId == 1 && i.CurrentIP == ADDRESS_1), 30000);
        var remote1 = module.Interfaces.Single(i => i.InterfaceId == 1);

        var address = new IPv4Address("10.20.30.40");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await module.SetStaticAddress(1, address, 16), Is.True);
            Assert.That(await module.SetZeroConfMode(1, false), Is.True);
            Assert.That(await module.SetDHCPMode(1, true), Is.True);
            Assert.That(ifaces[0].StaticIP, Is.EqualTo(ADDRESS_1), "not applied yet");
            Assert.That(await module.ApplyConfiguration(1), Is.True);
            Assert.That(ifaces[0].StaticIP, Is.EqualTo(address));
            Assert.That(ifaces[0].ZeroConf, Is.False);
            Assert.That(ifaces[0].DHCP, Is.True);
            Assert.That(await module.RenewDHCP(1), Is.False, "a static address is configured: NR_ACTION_NOT_SUPPORTED");
            Assert.That(await module.ReleaseDHCP(1), Is.False, "no address given by DHCP");
            Assert.That(await module.ApplyConfiguration(9), Is.False, "no such interface");
        }
        await Wait.UntilAsync(() => remote1.CurrentIP == address, 20000);
        Assert.That(remote1.CurrentIP, Is.EqualTo(address), "the remote device follows the applied address");

        Assert.That(await module.SetStaticAddress(1, IPv4Address.Empty, 0), Is.True);
        Assert.That(await module.ApplyConfiguration(1), Is.True);
        Assert.That(await module.RenewDHCP(1), Is.True);
        Assert.That(ifaces[0].CurrentIP, Is.EqualTo(SimulatedInterface.RENEWED));
        Assert.That(await module.ReleaseDHCP(1), Is.True);
        Assert.That(ifaces[0].CurrentIP, Is.EqualTo(IPv4Address.Empty));
    }

    private static T get<T>(AbstractMockGeneratedDevice generated, UID uid, ERDM_Parameter parameter, uint interfaceId)
    {
        var response = send(generated, uid, ERDM_Command.GET_COMMAND, parameter, PayloadTestTools.GetRequestData(parameter, interfaceId));
        assertAck(response);
        Assert.That(response.Value, Is.InstanceOf<T>());
        return (T)response.Value;
    }
    private static RDMMessage set(AbstractMockGeneratedDevice generated, UID uid, ERDM_Parameter parameter, object value)
        => send(generated, uid, ERDM_Command.SET_COMMAND, parameter, PayloadTestTools.SetRequestData(parameter, value));
    private static RDMMessage send(AbstractMockGeneratedDevice generated, UID uid, ERDM_Command command, ERDM_Parameter parameter, byte[]? data)
    {
        var request = createRequest(uid, command, parameter);
        if (data is not null)
            request.ParameterData = data;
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

    /// <summary>An interface that exists only in the test: DHCP is simulated, nothing is sent to a network.</summary>
    internal sealed class SimulatedInterface : Interface
    {
        public static readonly IPv4Address RENEWED = new IPv4Address("2.7.7.7");

        public bool Fail { get; set; }

        /// <summary><c>false</c>: the interface has neither a DHCP client nor Zeroconf.</summary>
        public bool HasDhcpAndZeroconf { get; init; } = true;
        public override bool SupportsDHCP => HasDhcpAndZeroconf;
        public override bool SupportsZeroConf => HasDhcpAndZeroconf;

        /// <summary>The number of handlers of PropertyChanged.</summary>
        public int Subscribers => (typeof(Interface).GetField(nameof(PropertyChanged), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(this) as Delegate)?.GetInvocationList().Length ?? 0;

        public SimulatedInterface(byte id, EARP_HardwareTypes type, string label, IPv4Address address, byte netmask, MACAddress mac)
            : base(id, type, label, address, netmask, mac)
        {
        }

        public void GiveDhcpAddress(IPv4Address address) => SetCurrentIP(address, 8, true);

        public override void RenewDHCP()
        {
            if (Fail)
                throw new InvalidOperationException("The DHCP client of the simulated interface failed");
            SetCurrentIP(RENEWED, 8, true);
        }

        public override void ReleaseDHCP()
        {
            if (Fail)
                throw new InvalidOperationException("The DHCP client of the simulated interface failed");
            SetCurrentIP(IPv4Address.Empty, 0, false);
        }

        public override void ApplyConfiguration(bool dhcp, bool zeroConf, IPv4Address staticIP, byte staticSubnetMask)
        {
            if (Fail)
                throw new InvalidOperationException("The simulated interface can not be configured");
            base.ApplyConfiguration(dhcp, zeroConf, staticIP, staticSubnetMask);
        }
    }
}
