using RDMSharp.Extensions.BytesParser;

namespace RDMSharpTests.RDM;

/// <summary>Answers of real devices read from bytes (as they come over Art-Net).</summary>
public class TestRDMMessageFromDevices
{
    /// <summary>
    /// A part of SLOT_INFO with ACK_OVERFLOW and message count 0 (captured from a Robe Forte, 125 bytes): an ACK_OVERFLOW, the other
    /// parts follow. It was taken as an ACK (the message count of 0 was taken as a sign of a wrong response type) and parsed alone.
    /// </summary>
    [Test]
    public void AckOverflowWithMessageCountZero()
    {
        var part = new RDMMessage
        {
            SourceUID = new UID(0x5253, 0x01118001),
            DestUID = new UID(0x1234, 0x123),
            TransactionCounter = 7,
            Command = ERDM_Command.GET_COMMAND_RESPONSE,
            Parameter = ERDM_Parameter.SLOT_INFO,
            ParameterData = Enumerable.Range(0, 125).Select(i => (byte)i).ToArray(),
        };
        part.PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK_OVERFLOW;
        part.ControllerFlags_or_MessageCounter = 0;

        var read = new RDMMessage(part.BuildMessage());

        Assert.That(read.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK_OVERFLOW));
        Assert.That(read.ParameterData, Has.Length.EqualTo(125));
    }

    /// <summary>A response type that does not exist with a PDL of 54 (captured from a Robe iBolt): taken as an ACK, as before.</summary>
    [Test]
    public void UnknownResponseTypeIsAnAck()
    {
        var answer = new RDMMessage
        {
            SourceUID = new UID(0x5253, 0x01),
            DestUID = new UID(0x1234, 0x123),
            Command = ERDM_Command.GET_COMMAND_RESPONSE,
            Parameter = ERDM_Parameter.SUPPORTED_PARAMETERS,
            ParameterData = new byte[54],
        };
        answer.PortID_or_Responsetype = 0x07;

        var read = new RDMMessage(answer.BuildMessage());

        Assert.That(read.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
    }

    /// <summary>A MAC address as text of 18 bytes that ends with a 0 (captured): "02:00:00:3A:00:2E\0".</summary>
    [Test]
    public void MacAddressTextEndingWithZero()
    {
        byte[] data = System.Text.Encoding.ASCII.GetBytes("02:00:00:3A:00:2E\0");
        Assert.That(data, Has.Length.EqualTo(18));

        var parsed = new MACAddressBytesStringParser().ParseToObject(ref data);

        Assert.That(parsed.ToString(), Is.EqualTo(new org.dmxc.wkdt.Network.MACAddress("02:00:00:3A:00:2E").ToString()));
        Assert.That(data, Is.Empty);
    }

    /// <summary>The MAC address text takes its 18 bytes, the field after it keeps its bytes; written it is 18 bytes again.</summary>
    [Test]
    public void MacAddressTextBeforeAnotherField()
    {
        var parser = new MACAddressBytesStringParser();
        byte[] data = System.Text.Encoding.ASCII.GetBytes("02:00:00:3A:00:2E\0").Concat(new byte[] { 0x12, 0x34 }).ToArray();

        var parsed = parser.ParseToObject(ref data);

        Assert.That(data, Is.EqualTo(new byte[] { 0x12, 0x34 }));
        byte[] written = parser.ParseToData(parsed);
        Assert.That(written, Has.Length.EqualTo(18));
        byte[] again = written;
        Assert.That(parser.ParseToObject(ref again).ToString(), Is.EqualTo(parsed.ToString()));
    }
}
