using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Text.Json;

namespace RDMSharpTests.Metadata;

/// <summary>
/// A manufacturer's own define of a standard parameter for one of its models (a model that implemented the parameter differently than
/// the standard): for devices of that model the parameter is described by it, for all others by the define of the standard.
/// </summary>
[NonParallelizable]
public class TestModelDefineOfStandardParameter
{
    private const ushort MANUFACTURER = 0x7D80;
    private const ushort MODEL = 20; // the model of MockGeneratedDevice1
    private const ushort OTHER_MODEL = 21;

    /// <summary>ENDPOINT_TO_UNIVERSE without the Endpoint ID: an empty request, the universe as the answer.</summary>
    private const string DEFINE = """
        {
          "name": "ENDPOINT_TO_UNIVERSE",
          "manufacturer_id": 32128,
          "device_model_id": 20,
          "pid": 2307,
          "version": 1,
          "get_request_subdevice_range": [ "root" ],
          "get_request": [],
          "get_response": [ { "name": "universe", "type": "uint16" } ]
        }
        """;

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
        MetadataFactory.AddModelDefineOfStandardParameter(JsonSerializer.Deserialize<MetadataJSONObjectDefine>(DEFINE)!);
    }

    [Test]
    public void TheDefineIsPickedForTheModelOnly()
    {
        var forModel = new ParameterBag(ERDM_Parameter.ENDPOINT_TO_UNIVERSE, MANUFACTURER, MODEL, 0x01000000);
        var forOtherModel = new ParameterBag(ERDM_Parameter.ENDPOINT_TO_UNIVERSE, MANUFACTURER, OTHER_MODEL, 0x01000000);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MetadataFactory.HasModelDefineOfStandardParameter(ERDM_Parameter.ENDPOINT_TO_UNIVERSE, MANUFACTURER, MODEL), Is.True);
            Assert.That(forModel.ManufacturerID, Is.EqualTo(MANUFACTURER), "the bag keeps the device: its define is not the one of the standard");
            Assert.That(forModel.DeviceModelID, Is.EqualTo(MODEL));
            Assert.That(forOtherModel.ManufacturerID, Is.Zero, "another model: the standard parameter");
            Assert.That(new ParameterBag(ERDM_Parameter.DMX_START_ADDRESS, MANUFACTURER, MODEL).ManufacturerID, Is.Zero, "another parameter");

            var define = MetadataFactory.GetDefine(forModel);
            Assert.That(define.ManufacturerID, Is.EqualTo(MANUFACTURER));
            Assert.That(define.GetRequest!.Value.GetIsEmpty(), Is.True);
            Assert.That(MetadataFactory.GetDefine(forOtherModel).ManufacturerID, Is.Zero);
            Assert.That(MetadataFactory.GetDefinedDataTreeObjectType(define, ERDM_Command.GET_COMMAND_RESPONSE), Is.Null,
                "the class of the standard has the Endpoint ID, the model's answer has not");
        }
        // raw bytes: the answer of such a device, only the universe
        Assert.That(MetadataFactory.ParsePayload(forModel, ERDM_Command.GET_COMMAND_RESPONSE, new byte[] { 0x00, 0x05 }, out _), Is.EqualTo((ushort)5));
    }

    [Test]
    public void ADefineOfAManufacturerParameterIsRefused()
    {
        var define = JsonSerializer.Deserialize<MetadataJSONObjectDefine>(DEFINE.Replace("\"pid\": 2307", "\"pid\": 32769"))!;
        Assert.That(() => MetadataFactory.AddModelDefineOfStandardParameter(define), Throws.ArgumentException);
    }

    [Test, MaxTime(60000)]
    public async Task AControllerReadsTheParameterOfTheModel()
    {
        var uid = new UID(MANUFACTURER, 0x0001);
        using var generated = new MockGeneratedDevice1(uid, new IModule[] { new UniverseModule(9) });
        await Wait.UntilAsync(() => generated.IsInitialized);
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.TryGetParameterValue(ERDM_Parameter.ENDPOINT_TO_UNIVERSE, out _), 30000);

        Assert.That(remote.TryGetParameterValue(ERDM_Parameter.ENDPOINT_TO_UNIVERSE, out object universe), Is.True);
        Assert.That(universe, Is.EqualTo((ushort)9));
    }

    /// <summary>The universe of a device of the model, kept as the value of ENDPOINT_TO_UNIVERSE.</summary>
    private sealed class UniverseModule : AbstractSimpleNumericParameterIDModule<ushort>
    {
        public override string DisplayName => "Universe";
        public UniverseModule(ushort universe) : base(universe, "Universe", ERDM_Parameter.ENDPOINT_TO_UNIVERSE, ERDM_CommandClass.GET)
        {
        }
    }
}
