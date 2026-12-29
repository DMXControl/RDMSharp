using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using System.Text.Json;
using static RDMSharp.Metadata.JSON.Command;

namespace RDMSharpTests.Metadata;

/// <summary>
/// A message only carries the UID: its data are read with the define of the model of the device once that is known, and are not
/// guessed as long as the defines differ from model to model. Manufacturer 0x7FF0 is the ESTA prototyping range, all data is invented.
/// </summary>
public class TestModelsOfDevices
{
    private const ushort MANUFACTURER = 0x7FF0;

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    private static MetadataJSONObjectDefine define(string name, string type = "uint8", ushort? model = null, int version = 1, string more = "")
        => JsonSerializer.Deserialize<MetadataJSONObjectDefine>($$"""
        {
          "name": "{{name}}",
          "manufacturer_id": {{MANUFACTURER}},
          {{(model is null ? "" : $"\"device_model_id\": {model},")}}
          "pid": 37376,
          "version": {{version}},
          "get_request_subdevice_range": [ "root" ],
          "get_request": [],
          "get_response": [ { "name": "level", "type": "{{type}}"{{more}} } ]
        }
        """)!;

    private static bool depends(params MetadataJSONObjectDefine[] defines) => MetadataFactory.dependsOnModel(defines, ECommandDublicate.GetResponse);

    [Test]
    public void OnlyAnotherNameOrOtherFieldsDependOnTheModel()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(depends(), Is.False);
            Assert.That(depends(define("Fan")), Is.False);
            Assert.That(depends(define("Fan"), define("Fan", version: 2)), Is.False, "versions of one define");
            Assert.That(depends(define("Fan"), define("Fan", model: 1, more: ", \"ranges\": [ { \"minimum\": 1, \"maximum\": 6 } ]")), Is.False, "only the range");
            Assert.That(depends(define("Fan"), define("Fan", "uint16", 1)), Is.True, "another type");
            Assert.That(depends(define("Fan"), define("Curve", model: 1)), Is.True, "another meaning");
            Assert.That(depends(define("Fan", model: 1), define("Curve", model: 2)), Is.True, "no define for all models");
        }
    }

    [Test]
    public void TheModelOfTheDeviceIsUsed()
    {
        const ERDM_Parameter PID = (ERDM_Parameter)0x9200;
        var known = new UID(MANUFACTURER, 0x0D0D0001);
        var unknown = new UID(MANUFACTURER, 0x0D0D0002);
        MetadataFactory.SetModelOfDevice(known, SubDevice.Root, new RDMDeviceInfo(deviceModelId: 0x0203, softwareVersionId: 7));
        MetadataFactory.SetModelOfDevice(known, new SubDevice(2), new RDMDeviceInfo(deviceModelId: 0x0204, softwareVersionId: 8));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MetadataFactory.GetParameterBagOfDevice(PID, known, SubDevice.Root), Is.EqualTo(new ParameterBag(PID, MANUFACTURER, 0x0203, 7)));
            Assert.That(MetadataFactory.GetParameterBagOfDevice(PID, known, new SubDevice(2)), Is.EqualTo(new ParameterBag(PID, MANUFACTURER, 0x0204, 8)));
            Assert.That(MetadataFactory.GetParameterBagOfDevice(PID, known, new SubDevice(3)), Is.EqualTo(new ParameterBag(PID, MANUFACTURER, 0x0203, 7)), "as its root");
            Assert.That(MetadataFactory.GetParameterBagOfDevice(PID, unknown, SubDevice.Root), Is.EqualTo(new ParameterBag(PID, MANUFACTURER)));
            Assert.That(MetadataFactory.GetParameterBagOfDevice(ERDM_Parameter.DEVICE_LABEL, known, SubDevice.Root), Is.EqualTo(new ParameterBag(ERDM_Parameter.DEVICE_LABEL)));
        }
    }

    [Test]
    public void AMessageIsReadWithTheDefineOfItsModel()
    {
        const ERDM_Parameter PID = (ERDM_Parameter)0x9201;
        var uid = new UID(MANUFACTURER, 0x0D0D0003);
        var info = new RDMDeviceInfo(deviceModelId: 0x0D01, softwareVersionId: 1);
        Assert.That(MetadataFactory.TryAddDefineFromJson(uid, info, PID, TestAddDefineFromJson.MakeJson(MANUFACTURER, (ushort)PID), out _, out var reason), Is.True, reason);
        var message = new RDMMessage
        {
            SourceUID = uid,
            DestUID = new UID(MANUFACTURER, 1),
            Command = ERDM_Command.GET_COMMAND_RESPONSE,
            Parameter = PID,
            ParameterData = [0xFF],
        };
        Assert.That(message.Value, Is.Null, "the model is not known yet");
        Assert.That(message.ToString(), Does.Contain("Data: FF"));

        MetadataFactory.SetModelOfDevice(uid, SubDevice.Root, info);
        Assert.That(message.Value, Is.EqualTo((byte)0xFF));
        Assert.That(message.ToString(), Does.Contain("Value: 255").And.Not.Contain("Data:"));
    }
}
