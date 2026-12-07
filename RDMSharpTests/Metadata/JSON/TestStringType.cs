using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON.OneOfTypes;
using RDMSharp.RDM;
using System.Text;

namespace RDMSharpTests.Metadata.JSON
{
    public class TestStringType
    {
        [TearDown]
        public void Teardown()
        {
            Console.OutputEncoding = Encoding.Default;
        }
        [Test]
        public void TestUTF8_Works()
        {
            Console.OutputEncoding = Encoding.UTF8;
            string originalString = "Ä";
            byte[] originalBytes = new byte[] { 195, 132 };
            byte[] byteArray = Encoding.UTF8.GetBytes(originalString);
            string resultString = Encoding.UTF8.GetString(byteArray);
            byte[] resultByteArray = Encoding.UTF8.GetBytes(originalString);


            Assert.That(resultString, Is.EqualTo(originalString));
            Assert.That(byteArray, Is.EqualTo(originalBytes));
            Assert.That(resultByteArray, Is.EqualTo(originalBytes));
        }
        [Test]
        public void TestMany()
        {
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, null, null, null, null, null);
            Assert.That(stringType.MinLength, Is.Null);
            Assert.That(stringType.MaxLength, Is.Null);


            Assert.DoesNotThrow(() =>
            {
                PDL pdl = stringType.GetDataLength();
                Assert.That(pdl.Value, Is.Null);
                Assert.That(pdl.MinLength, Is.Zero);
                Assert.That(pdl.MaxLength, Is.EqualTo(PDL.MAX_LENGTH));
            });

            stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, 1, 32, null, null, null);
            Assert.DoesNotThrow(() =>
            {
                PDL pdl = stringType.GetDataLength();
                Assert.That(pdl.Value, Is.Null);
                Assert.That(pdl.MinLength, Is.EqualTo(1));
                Assert.That(pdl.MaxLength, Is.EqualTo(32));
            });

            stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, 1, 32, 0, 34, null);
            Assert.DoesNotThrow(() =>
            {
                PDL pdl = stringType.GetDataLength();
                Assert.That(pdl.Value, Is.Null);
                Assert.That(pdl.MinLength, Is.Zero);
                Assert.That(pdl.MaxLength, Is.EqualTo(34));
            });

            Assert.Throws(typeof(ArgumentException), () => stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "sting", null, null, null, null, null, null, null));
        }
        [Test]
        public void TestParseFixedLengthASCII()
        {
            Console.OutputEncoding = Encoding.ASCII;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, null, 5, true);
            string str = "qwert";
            DataTree dataTree = new DataTree("NAME", 0, str);
            byte[] data = stringType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[] { 113, 119, 101, 114, 116 }));
            DataTree reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(reverseDataTree, Is.EqualTo(dataTree));
            }
        }
        [Test]
        public void TestParseFixedLengthInBytesUTF8()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, null, null, minBytes: 8, maxBytes: 8, null);
            string str = "ÄÜÖß";
            DataTree dataTree = new DataTree("NAME", 0, str);
            byte[] data = stringType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[] { 195, 132, 195, 156, 195, 150, 195, 159 }));
            DataTree reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(reverseDataTree, Is.EqualTo(dataTree));
            }
        }
        [Test]
        public void TestParseFixedSizeNullPadded()
        {
            Console.OutputEncoding = Encoding.UTF8;
            // e.g. E1.33 Scope: fixed 63 octets, null terminated and padded
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, null, 7, minBytes: 8, maxBytes: 8, null);
            DataTree dataTree = new DataTree("NAME", 0, "Äb");
            byte[] data = stringType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[] { 195, 132, 98, 0, 0, 0, 0, 0 }));

            // followed by further fields: the whole padding has to be consumed
            data = data.Concat(new byte[] { 0x11, 0x22 }).ToArray();
            DataTree reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Is.EqualTo(new byte[] { 0x11, 0x22 }));
                Assert.That(reverseDataTree, Is.EqualTo(dataTree));
                Assert.That(reverseDataTree.Issues, Is.Null);
            }

            // empty string is only padding
            dataTree = new DataTree("NAME", 0, string.Empty);
            data = stringType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[8]));
            reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(reverseDataTree, Is.EqualTo(dataTree));
            }

            // characters after the Null-Terminator inside the field
            data = new byte[] { 65, 0, 66, 0, 0, 0, 0, 0, 0x11 };
            reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Is.EqualTo(new byte[] { 0x11 }));
                Assert.That(reverseDataTree.Value, Is.EqualTo("A"));
                Assert.That(reverseDataTree.Issues, Is.Not.Null);
            }

            // too short data
            data = new byte[] { 65, 66, 0 };
            reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(reverseDataTree.Value, Is.EqualTo("AB"));
                Assert.That(reverseDataTree.Issues, Is.Not.Null);
            }
        }
        [Test]
        public void TestParseFixedSizeWithoutNullTerminator()
        {
            // E1.33 Scope: 63 octets, at least one null required => maxLength 62 in the define
            var stringType = new StringType("scope", null, null, null, "string", null, null, null, 62, minBytes: 63, maxBytes: 63, null);
            byte[] data = Enumerable.Repeat((byte)'a', 63).Concat(new byte[] { 0x11 }).ToArray();
            var dataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Is.EqualTo(new byte[] { 0x11 }));
                Assert.That(dataTree.Value, Is.EqualTo(new string('a', 63)));
                Assert.That(dataTree.Issues, Is.Not.Null);
                Assert.That(dataTree.Issues!.Select(i => i.ToString()), Has.Some.Contains(nameof(StringType.MaxLength)));
            }

            // FTC_FILELIST suffix: 6 octets, no null required => filled completely is valid
            stringType = new StringType("file_suffix", null, null, null, "string", null, null, null, 6, minBytes: 6, maxBytes: 6, null);
            data = Encoding.ASCII.GetBytes("abcdef");
            dataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(dataTree.Value, Is.EqualTo("abcdef"));
                Assert.That(dataTree.Issues, Is.Null);
            }
        }
        [Test]
        public void TestParseRangedLengthUTF8()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, 4, 6, null, null, null);
            string str = "ÄÜÖß";
            DataTree dataTree = new DataTree("NAME", 0, str);
            byte[] data = stringType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[] { 195, 132, 195, 156, 195, 150, 195, 159 }));
            DataTree reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(reverseDataTree, Is.EqualTo(dataTree));
            }
        }
        [Test]
        public void TestParseRangedLengthUTF8Mixed()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, 4, 6, 4, 8, null);
            string str = "ÄUÖS";
            DataTree dataTree = new DataTree("NAME", 0, str);
            byte[] data = stringType.ParsePayloadToData(dataTree).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(new byte[] { 195, 132, 85, 195, 150, 83 }));
            DataTree reverseDataTree = stringType.ParseDataToPayload(ref data);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(data, Has.Length.Zero);
                Assert.That(reverseDataTree, Is.EqualTo(dataTree));
            }
        }

        [Test]
        public void TestParseExceptions()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, 3, 6, 5, 8, null);
            string? str = "12";
            DataTree dataTree = new DataTree("NAME FAIL", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));
            dataTree = new DataTree("NAME", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));
            str = "1234";
            dataTree = new DataTree("NAME", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));
            str = "1234567";
            dataTree = new DataTree("NAME", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));

            stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, null, null, 5, 8, null);

            str = "ÄÖÜ4567";
            dataTree = new DataTree("NAME", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));
            str = "ÄÖÜÜÖÄ";
            dataTree = new DataTree("NAME", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));
            str = null;
            dataTree = new DataTree("NAME", 0, str);
            Assert.Throws(typeof(ArithmeticException), () => stringType.ParsePayloadToData(dataTree));
        }

        [Test]
        public void TestParseBadFormatedData1()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, null, null, 2, 8, null);
            byte[] data = new byte[] { 195, 132, 0, 0, 0, 0 };
            var dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo("Ä"));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(1));

            data = new byte[] { 195, 132, 0, 0, 119, 0 };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo("Ä"));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(2));

            data = new byte[] { 0, 0, 0, 0, 0, 0 };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo(string.Empty));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(1));

            data = new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo(string.Empty));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(2));

            data = new byte[] { };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo(string.Empty));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(1));

            data = new byte[] { 195, 132, 195, 132, 195, 132, 195, 132, 0 };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo("ÄÄÄÄ"));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(1));
            data = new byte[] { 195, 132, 195, 132, 195, 132, 195, 132, 119, 119, 0 };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo("ÄÄÄÄ"));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(1));
        }
        [Test]
        public void TestParseBadFormatedData2()
        {
            Console.OutputEncoding = Encoding.UTF8;
            var stringType = new StringType("NAME", "DISPLAY_NAME", "NOTES", null, "string", null, null, 2, 4, null, null, null);
            byte[] data = new byte[] { 195, 132, 0, 0, 0, 0 };
            var dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo("Ä"));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(2));

            data = new byte[] { 195, 132, 119, 119, 119, 119, 0 };
            dataTree = stringType.ParseDataToPayload(ref data);
            Assert.That(dataTree.Value, Is.EqualTo("Äwwww"));
            Assert.That(dataTree.Issues, Has.Length.EqualTo(1));
        }
    }
}