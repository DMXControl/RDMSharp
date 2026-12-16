using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON.OneOfTypes;
using RDMSharp.RDM;

namespace RDMSharpTests.Metadata.JSON
{
    public class TestPD_EnvelopeType
    {
        [Test]
        public void TestMany()
        {
            var pdEnvelopeType = new PD_EnvelopeType("NAME", "DISPLAY_NAME", "NOTES", null, "pdEnvelope", 2);
            Assert.That(pdEnvelopeType.Length, Is.EqualTo(2));

            Assert.DoesNotThrow(() =>
            {
                // the length byte and the 2 bytes of parameter data
                PDL pdl = pdEnvelopeType.GetDataLength();
                Assert.That(pdl.Value, Is.EqualTo(3));
            });

            Assert.Throws(typeof(ArgumentException), () => pdEnvelopeType = new PD_EnvelopeType("NAME", "DISPLAY_NAME", "NOTES", null, "pdEnvelop", 2));

        }

        [Test]
        public void TestParseData1()
        {
            var pdEnvelopeType = new PD_EnvelopeType("NAME", "DISPLAY_NAME", "NOTES", null, "pdEnvelope", 2);
            var dataTree = new DataTree(pdEnvelopeType.Name, 0, new byte[] { 0x12, 0x34 });
            var data = pdEnvelopeType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[] { 0x02, 0x12, 0x34 }), "the length byte, then the parameter data");

            var rest = data.Concat(new byte[] { 0xFF }).ToArray();
            var dataTreeResult = pdEnvelopeType.ParseDataToPayload(ref rest);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataTreeResult.Value, Is.EqualTo(new byte[] { 0x12, 0x34 }));
                Assert.That(dataTreeResult.Issues, Is.Null.Or.Empty);
                Assert.That(rest, Is.EqualTo(new byte[] { 0xFF }), "only the envelope is taken");
            }
        }

        [Test]
        public void TestParseDataEmptyAndShort()
        {
            var pdEnvelopeType = new PD_EnvelopeType("NAME", null, null, null, "pdEnvelope", null);
            Assert.That(pdEnvelopeType.ParsePayloadToData(new DataTree("NAME", 0, null)).SelectMany(en => en), Is.EqualTo(new byte[] { 0x00 }), "no data: length 0");

            var data = new byte[] { 0x00 };
            Assert.That(pdEnvelopeType.ParseDataToPayload(ref data).Value, Is.EqualTo(Array.Empty<byte>()));
            Assert.That(data, Is.Empty);

            data = new byte[] { 0x05, 0x01 };
            var tree = pdEnvelopeType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(tree.Value, Is.EqualTo(new byte[] { 0x01 }));
                Assert.That(tree.Issues, Is.Not.Empty, "5 bytes announced, 1 follows");
            }

            data = Array.Empty<byte>();
            Assert.That(pdEnvelopeType.ParseDataToPayload(ref data).Issues, Is.Not.Empty, "no length byte");
        }
    }
}