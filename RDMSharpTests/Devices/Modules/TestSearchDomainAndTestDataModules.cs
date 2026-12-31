using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>SEARCH_DOMAIN (E1.33) and TEST_DATA (E1.37-5).</summary>
public class TestSearchDomainAndTestDataModules
{
    private static readonly UID CONTROLLER_UID = new UID(0x1fff + (ushort)ERDM_Parameter.TEST_DATA, 441);
    private static readonly UID DEVICE_UID = new UID(123 + (ushort)ERDM_Parameter.TEST_DATA, 442);

    private SearchDomainTestDataMockDevice? generated;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [SetUp]
    public async Task Setup()
    {
        generated = new SearchDomainTestDataMockDevice(DEVICE_UID);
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
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new SearchDomainModule().DisplayName, Is.EqualTo("Search Domain"));
            Assert.That(new TestDataModule().DisplayName, Is.EqualTo("Test Data"));
            Assert.That(generated!.Modules.OfType<SearchDomainModule>().Single().SearchDomain, Is.EqualTo("show.lan."));
        }
    }

    [Test]
    public void TestPattern()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TestDataModule.Pattern(0), Is.Empty);
            Assert.That(TestDataModule.Pattern(3), Is.EqualTo(new byte[] { 0, 1, 2 }));
            Assert.That(TestDataModule.Pattern(258)[256..], Is.EqualTo(new byte[] { 0, 1 }), "after 0xFF again from 0");
        }
    }

    [Test]
    public void TestGenerated()
    {
        var answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.SEARCH_DOMAIN, Array.Empty<byte>());
        Assert.That(answer.Value, Is.EqualTo("show.lan."));

        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.TEST_DATA, new byte[] { 0x00, 0x05 });
        Assert.That(answer.ParameterData, Is.EqualTo(new byte[] { 0, 1, 2, 3, 4 }));
        // E1.37-5 4.8: up to 4096 bytes, longer than one message with ACK_OVERFLOW
        var received = new List<byte>();
        do
        {
            answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.TEST_DATA, new byte[] { 0x10, 0x00 });
            Assert.That(answer.ParameterData, Has.Length.LessThanOrEqualTo(TestDataModule.MAX_LOOPBACK_LENGTH));
            received.AddRange(answer.ParameterData);
        } while (answer.ResponseType == ERDM_ResponseType.ACK_OVERFLOW && received.Count < 8192);
        Assert.That(answer.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "the last page");
        Assert.That(received, Is.EqualTo(TestDataModule.Pattern(4096)));
        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.TEST_DATA, new byte[] { 0x10, 0x01 });
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE), "more than 4096");
        answer = request(ERDM_Command.GET_COMMAND, ERDM_Parameter.TEST_DATA, new byte[] { 0x05 });
        Assert.That(answer.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));

        answer = request(ERDM_Command.SET_COMMAND, ERDM_Parameter.TEST_DATA, new byte[] { 0xAA, 0x55, 0x00, 0xFF });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(answer.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(answer.ParameterData, Is.EqualTo(new byte[] { 0xAA, 0x55, 0x00, 0xFF }), "sent back");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteDevice()
    {
        using MockDevice mockDevice = new MockDevice(DEVICE_UID);
        while (!mockDevice.IsInitialized)
            await Task.Delay(100);

        // the length of a pattern is no index: it is not asked for every length while the device is read
        Assert.That(mockDevice.ParameterMetadataBag.TryGetValue(ERDM_Parameter.TEST_DATA, out var metadata) ? metadata.RequestResponseHistory : [], Is.Empty);

        var domain = mockDevice.Modules.OfType<SearchDomainModule>().Single();
        await Wait.UntilAsync(() => domain.SearchDomain == "show.lan.");
        Assert.That(domain.SearchDomain, Is.EqualTo("show.lan."));
        Assert.That(await domain.SetSearchDomain(""), Is.True);
        await Wait.UntilAsync(() => generated!.Modules.OfType<SearchDomainModule>().Single().SearchDomain == SearchDomainModule.DEFAULT_DOMAIN);
        Assert.That(generated!.Modules.OfType<SearchDomainModule>().Single().SearchDomain, Is.EqualTo(SearchDomainModule.DEFAULT_DOMAIN), "empty is the default");

        var test = mockDevice.Modules.OfType<TestDataModule>().Single();
        Assert.That(await test.RequestPattern(200), Is.EqualTo(TestDataModule.Pattern(200)));
        var data = Enumerable.Range(0, TestDataModule.MAX_LOOPBACK_LENGTH).Select(i => (byte)(i * 7)).ToArray();
        Assert.That(await test.Loopback(data), Is.EqualTo(data));
        Assert.That(await test.RequestPattern(1000), Is.EqualTo(TestDataModule.Pattern(1000)), "with ACK_OVERFLOW");
        await Assert.ThatAsync(() => test.Loopback(new byte[TestDataModule.MAX_LOOPBACK_LENGTH + 1]), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    private RDMMessage request(ERDM_Command command, ERDM_Parameter parameter, byte[] data)
    {
        var request = new RDMMessage()
        {
            Command = command,
            DestUID = DEVICE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
            ParameterData = data,
        };
        var response = generated!.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        return response!;
    }

    private sealed class SearchDomainTestDataMockDevice : MockGeneratedDevice1
    {
        public SearchDomainTestDataMockDevice(UID uid) : base(uid, new IModule[] { new SearchDomainModule("show.lan."), new TestDataModule() })
        {
        }
    }
}
