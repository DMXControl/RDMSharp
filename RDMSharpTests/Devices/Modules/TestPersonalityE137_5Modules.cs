using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// DMX_PERSONALITY_ID and DEVICE_INFO_OFFSTAGE (E1.37-5): the fixed IDs of the personalities and the DEVICE_INFO in another
/// personality without switching to it.
/// </summary>
public class TestPersonalityE137_5Modules
{
    private PersonalityMockDevice? generated;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.DEVICE_INFO_OFFSTAGE, 421);
    private static readonly UID DEVCIE_UID = new UID(123 + (ushort)ERDM_Parameter.DEVICE_INFO_OFFSTAGE, 422);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new PersonalityMockDevice(DEVCIE_UID);
        while (!generated.IsInitialized)
            await Task.Delay(100);
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
    }

    [Test]
    public void TestDisplayNames()
    {
        Assert.That(generated!.Modules.OfType<DMXPersonalityIdModule>().Single().DisplayName, Is.EqualTo("DMX Personality IDs"));
        Assert.That(generated.Modules.OfType<DeviceInfoOffstageModule>().Single().DisplayName, Is.EqualTo("Device Info Offstage"));
    }

    [Test]
    public void TestGetPersonalityId()
    {
        var response = request(ERDM_Parameter.DMX_PERSONALITY_ID, new byte[] { 0x02 });
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        Assert.That(response.Value, Is.EqualTo(new RDMPersonalityId(2, 0x1000, 0x0002)));
    }

    [Test]
    public void TestGetOffstage()
    {
        var response = request(ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new GetDeviceInfoOffstageRequest(3, 0, 0).ToPayloadData());
        Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
        var offstage = (GetDeviceInfoOffstageResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(offstage.RootPersonality, Is.EqualTo(3));
            Assert.That(offstage.Dmx512Footprint, Is.EqualTo(9), "the footprint of personality 3");
            Assert.That(offstage.Dmx512CurrentPersonality, Is.EqualTo(3));
            Assert.That(generated!.DeviceInfo.Dmx512CurrentPersonality, Is.EqualTo(1), "the device stays in its personality");
        }

        response = request(ERDM_Parameter.DEVICE_INFO_OFFSTAGE, new GetDeviceInfoOffstageRequest(9, 0, 0).ToPayloadData());
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "no personality 9");
    }

    [Test, Retry(3)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVCIE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        var ids = mockDevice.Modules.OfType<DMXPersonalityIdModule>().Single();
        await Wait.UntilAsync(() => ids.Ids.Count == 3);
        Assert.That(ids.Ids.Select(i => i.MinorPersonalityId), Is.EqualTo(new uint[] { 1, 2, 3 }));

        var offstage = mockDevice.Modules.OfType<DeviceInfoOffstageModule>().Single();
        var info = await offstage.Request(2);
        Assert.That(info, Is.Not.Null);
        Assert.That(info!.Dmx512Footprint, Is.EqualTo(8));
        Assert.That(offstage.Infos.Keys, Does.Contain((byte)2));
    }

    private RDMMessage request(ERDM_Parameter parameter, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    class PersonalityMockDevice : MockGeneratedDevice1
    {
        public PersonalityMockDevice(UID uid) : base(uid, new IModule[]
        {
            new DMXPersonalityIdModule(new RDMPersonalityId(1, 0x1000, 1), new RDMPersonalityId(2, 0x1000, 2), new RDMPersonalityId(3, 0x1000, 3)),
            new DeviceInfoOffstageModule(),
        })
        {
        }
    }
}
