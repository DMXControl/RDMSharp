using RDMSharp.Metadata;

namespace RDMSharpTests.Metadata;

/// <summary>Defines of one's own added while the program runs (<see cref="MetadataFactory.TryAddOwnDefine"/>).</summary>
public class TestOwnDefines
{
    private const ushort MANUFACTURER = 0x7FF3;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static string define(string name, ushort pid, ushort? model = null, uint? software = null, string type = "uint8")
    {
        string ids = (model is ushort m ? $"\"device_model_id\": {m}, " : "") + (software is uint s ? $"\"software_version_id\": {s}, " : "");
        return $$"""
            {
              "name": "{{name}}",
              "manufacturer_id": {{MANUFACTURER}},
              {{ids}}"pid": {{pid}},
              "version": 1,
              "get_request_subdevice_range": [ "root" ],
              "get_request": [],
              "get_response": [ { "name": "value", "type": "{{type}}" } ]
            }
            """;
    }

    private static MetadataJSONObjectDefine? defineOf(ushort pid, ushort? model = null, uint? software = null)
        => MetadataFactory.GetDefine(new ParameterBag((ERDM_Parameter)pid, MANUFACTURER, model, software));

    [Test]
    public void TestRefused()
    {
        Assert.That(MetadataFactory.TryAddOwnDefine("  ", out var key, out var reason), Is.False);
        Assert.That(key, Is.Null);
        Assert.That(reason, Does.Contain("empty"));

        Assert.That(MetadataFactory.TryAddOwnDefine("{ no json", out key, out reason), Is.False);
        Assert.That(key, Is.Null);
        Assert.That(reason, Is.Not.Empty);

        Assert.That(MetadataFactory.TryAddOwnDefine("{ \"name\": \"ONLY_A_NAME\" }", out key, out reason), Is.False);
        Assert.That(key, Is.Null);
        Assert.That(reason, Does.StartWith("The JSON does not fit the schema"));

        Assert.That(MetadataFactory.RemoveOwnDefine(null!), Is.False);
        Assert.That(MetadataFactory.RemoveOwnDefine("0x7FF3:0xFFFF:*:*"), Is.False, "nothing added with this key");
    }

    [Test]
    public void TestAddedComesFirstAndGoesAgain()
    {
        const ushort pid = 0x8F01;
        Assert.That(defineOf(pid)?.Name, Is.Not.EqualTo("OWN_8F01"));

        Assert.That(MetadataFactory.TryAddOwnDefine(define("OWN_8F01", pid), out var key, out var reason), Is.True, reason);
        try
        {
            Assert.That(key, Is.EqualTo("0x7FF3:0x8F01:*:*"));
            Assert.That(reason, Is.Null);
            Assert.That(defineOf(pid)?.Name, Is.EqualTo("OWN_8F01"));
            Assert.That(defineOf(pid, 0x0005, 42)?.Name, Is.EqualTo("OWN_8F01"), "for every model and software");

            // the same manufacturer, PID, model and software: replaced, the cached define is not kept
            Assert.That(MetadataFactory.TryAddOwnDefine(define("OWN_8F01_B", pid, type: "uint16"), out var again, out _), Is.True);
            Assert.That(again, Is.EqualTo(key));
            Assert.That(defineOf(pid)?.Name, Is.EqualTo("OWN_8F01_B"));
        }
        finally
        {
            Assert.That(MetadataFactory.RemoveOwnDefine(key!), Is.True);
        }
        Assert.That(defineOf(pid)?.Name, Is.Not.EqualTo("OWN_8F01_B"), "removed: no longer found");
        Assert.That(MetadataFactory.RemoveOwnDefine(key!), Is.False, "removed already");
    }

    [Test]
    public void TestTheMostSpecificFits()
    {
        const ushort pid = 0x8F02;
        var keys = new List<string>();
        try
        {
            foreach (var (name, model, software) in new (string, ushort?, uint?)[] { ("ALL", null, null), ("MODEL", 0x0005, null), ("SOFTWARE", 0x0005, 7) })
            {
                Assert.That(MetadataFactory.TryAddOwnDefine(define(name, pid, model, software), out var key, out var reason), Is.True, reason);
                keys.Add(key!);
            }
            Assert.That(keys, Is.EqualTo(new[] { "0x7FF3:0x8F02:*:*", "0x7FF3:0x8F02:0x0005:*", "0x7FF3:0x8F02:0x0005:7" }));

            Assert.That(defineOf(pid, 0x0005, 7)?.Name, Is.EqualTo("SOFTWARE"));
            Assert.That(defineOf(pid, 0x0005, 8)?.Name, Is.EqualTo("MODEL"), "another software of the model");
            Assert.That(defineOf(pid, 0x0006, 7)?.Name, Is.EqualTo("ALL"), "another model");

            // without the one of the software, the one of the model fits it
            Assert.That(MetadataFactory.RemoveOwnDefine(keys[2]), Is.True);
            Assert.That(defineOf(pid, 0x0005, 7)?.Name, Is.EqualTo("MODEL"));
        }
        finally
        {
            foreach (var key in keys)
                MetadataFactory.RemoveOwnDefine(key);
        }
    }
}
