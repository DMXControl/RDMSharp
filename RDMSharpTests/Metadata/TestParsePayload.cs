using RDMSharp.Metadata;
using RDMSharp.PayloadObject;

namespace RDMSharpTests.Metadata;

/// <summary>
/// <see cref="MetadataFactory.ParsePayload"/> parses parameter data that do not come in one <see cref="RDMMessage"/>, e.g. the parts of an
/// ACK_OVERFLOW sequence put together.
/// </summary>
public class TestParsePayload
{
    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    [Test]
    public void DataLongerThanOneMessage()
    {
        // 50 responders on one endpoint: 6 + 50 * 6 = 306 bytes, more than the 231 of one message
        var uids = Enumerable.Range(1, 50).Select(i => new UID(0x7FF0, (uint)i)).ToArray();
        var data = new GetEndpointRespondersResponse(3, 7, uids).ToPayloadData();
        Assert.That(data, Has.Length.EqualTo(306));

        var parsed = MetadataFactory.ParsePayload(new ParameterBag(ERDM_Parameter.ENDPOINT_RESPONDERS), ERDM_Command.GET_COMMAND_RESPONSE, data,
            out string reason);
        Assert.That(reason, Is.Null);
        var responders = (GetEndpointRespondersResponse)parsed;
        Assert.That(responders.EndpointId, Is.EqualTo(3));
        Assert.That(responders.ListChangedNumber, Is.EqualTo(7));
        Assert.That(responders.UIDs, Is.EqualTo(uids));
    }

    [Test]
    public void TheSameAsTheValueOfAMessage()
    {
        var info = new RDMDeviceInfo(deviceModelId: 0x0102, softwareVersionId: 0x00020001, dmx512Footprint: 12, dmx512StartAddress: 1);
        var message = new RDMMessage
        {
            SourceUID = new UID(0x7FF0, 1),
            DestUID = new UID(0x7FF0, 2),
            Command = ERDM_Command.GET_COMMAND_RESPONSE,
            Parameter = ERDM_Parameter.DEVICE_INFO,
            ParameterData = info.ToPayloadData(),
        };
        var parsed = MetadataFactory.ParsePayload(new ParameterBag(ERDM_Parameter.DEVICE_INFO), ERDM_Command.GET_COMMAND_RESPONSE,
            info.ToPayloadData(), out _);
        Assert.That(parsed, Is.EqualTo(message.Value));
        Assert.That(((RDMDeviceInfo)parsed).DeviceModelId, Is.EqualTo(0x0102));
    }

    [Test]
    public void DataThatDoNotFitTheDefineAreNotParsed()
    {
        var parsed = MetadataFactory.ParsePayload(new ParameterBag(ERDM_Parameter.DEVICE_INFO), ERDM_Command.GET_COMMAND_RESPONSE, [1, 2, 3],
            out string reason);
        Assert.That(parsed, Is.Null);
        Assert.That(reason, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void NoDataNothingParsed()
    {
        Assert.That(MetadataFactory.ParsePayload(new ParameterBag(ERDM_Parameter.DEVICE_INFO), ERDM_Command.GET_COMMAND_RESPONSE, [], out _), Is.Null);
    }
}
