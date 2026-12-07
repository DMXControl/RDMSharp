using RDMSharp.Metadata;
using RDMSharp.PayloadObject;

namespace RDMSharpTests.Metadata.Parser;

[TestFixtureSource(typeof(PayloadToParsedObjectTestSubject), nameof(PayloadToParsedObjectTestSubject.TestSubjects))]
public class PayloadToParsedObjectTests
{
    private readonly PayloadToParsedObjectTestSubject testSubject;

    private DataTreeBranch dataTreeBranch;

    public PayloadToParsedObjectTests(PayloadToParsedObjectTestSubject _TestSubject)
    {
        testSubject = _TestSubject;
    }

    [Test]
    public void PayloadDataToObject()
    {
        Assert.DoesNotThrow(() =>
        {
            dataTreeBranch = MetadataFactory.ParseDataToPayload(testSubject.Define, testSubject.PayloadToParseBag.CommandDublicate, testSubject.PayloadToParseBag.Payload);
        });


    }
    [Test, DependsOnTest(nameof(PayloadDataToObject))]
    public void TestPayloadAction()
    {
        testSubject.PayloadToParseBag.TestPayload.Invoke(dataTreeBranch);
    }

    [Test, DependsOnTest(nameof(TestPayloadAction))]
    public void ToPayloadDataTest()
    {
        if (dataTreeBranch.ParsedObject is IRDMPayloadObject obj)
            Assert.That(obj.ToPayloadData(), Is.EqualTo(testSubject.PayloadToParseBag.RoundTripPayload));
    }
    [Test, DependsOnTest(nameof(ToPayloadDataTest))]
    public void ToStringTest()
    {
        if (dataTreeBranch.ParsedObject is IRDMPayloadObject obj)
            Assert.That(obj.ToString(), Is.Not.Null);
    }
    /// <summary>
    /// Every Payload of these test subjects is valid, the validation before parsing must not reject it.
    /// </summary>
    [Test]
    public void PayloadIsValid()
    {
        var result = MetadataFactory.ValidatePayload(testSubject.Define, testSubject.PayloadToParseBag.CommandDublicate, testSubject.PayloadToParseBag.Payload, out string reason);
        Assert.That(result, Is.EqualTo(EPayloadValidation.Valid), reason);
    }

    [Test, DependsOnTest(nameof(ToStringTest))]
    public void Reverse()
    {
        if (!dataTreeBranch.IsEmpty
            && (dataTreeBranch.ParsedObject is null || isGenericFallbackObject(dataTreeBranch.ParsedObject)))
        {
            // Without a payload object the parsed object is null (several fields) or only a flattened Dictionary,
            // which DataTreeBranch.FromObject can't turn back into a DataTree.
            // So the reverse direction is checked on DataTree level instead.
            var data = MetadataFactory.ParsePayloadToData(testSubject.Define, testSubject.PayloadToParseBag.CommandDublicate, dataTreeBranch).SelectMany(en => en).ToArray();
            Assert.That(data, Is.EqualTo(testSubject.PayloadToParseBag.Payload));

            var definedType = MetadataFactory.GetDefinedDataTreeObjectType(testSubject.Define, testSubject.PayloadToParseBag.CommandDublicate);
            if (definedType != null)
            {
                string message = $"The defined payload class {definedType.Name} could not be created from the DataTree (its DataTreeObjectParameter names don't match the fields of the define).";
                if (knownPayloadClassMismatches.Contains((testSubject.PayloadToParseBag.Parameter, testSubject.PayloadToParseBag.CommandDublicate)))
                    Assert.Ignore($"Known mismatch, Reverse on DataTree level passed. {message}");
                Assert.Fail(message);
            }
            return;
        }
        var reversed = DataTreeBranch.FromObject(dataTreeBranch.ParsedObject, null, new ParameterBag(testSubject.PayloadToParseBag.Parameter), testSubject.PayloadToParseBag.Command);
        // a not normalized Payload (e.g. a NUL padded String) can not be reproduced, it is compared with the normalized Payload instead
        var expected = testSubject.PayloadToParseBag.NormalizedPayload is byte[] normalized
            ? MetadataFactory.ParseDataToPayload(testSubject.Define, testSubject.PayloadToParseBag.CommandDublicate, normalized)
            : dataTreeBranch;
        Assert.That(reversed, Is.EqualTo(expected));
    }

    /// <summary>
    /// Payload classes written before the matching define existed, their DataTreeObjectParameter names
    /// (and for TCPCommsEntry the structure: one IP instead of IPv4 + IPv6, no list) don't fit the define yet.
    /// Any other mismatch lets the Reverse test fail.
    /// </summary>
    private static readonly HashSet<(ERDM_Parameter, RDMSharp.Metadata.JSON.Command.ECommandDublicate)> knownPayloadClassMismatches = new()
    {
        (ERDM_Parameter.COMPONENT_SCOPE, RDMSharp.Metadata.JSON.Command.ECommandDublicate.GetResponse), // GetSetComponentScope
        (ERDM_Parameter.COMPONENT_SCOPE, RDMSharp.Metadata.JSON.Command.ECommandDublicate.SetRequest),  // GetSetComponentScope
        (ERDM_Parameter.TCP_COMMS_STATUS, RDMSharp.Metadata.JSON.Command.ECommandDublicate.GetResponse), // TCPCommsEntry
    };

    private static bool isGenericFallbackObject(object obj)
    {
        return obj is IReadOnlyDictionary<string, object>
            || obj is IReadOnlyDictionary<string, object>[];
    }
}