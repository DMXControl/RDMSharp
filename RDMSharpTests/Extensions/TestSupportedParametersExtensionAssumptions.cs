using RDMSharp.Extensions.SupportedParametersExtension;
using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device;
using System.ComponentModel;
using static RDMSharp.AbstractRDMCache;

namespace RDMSharpTests.Extensions;

/// <summary>
/// The parameters the basic extension adds to the SUPPORTED_PARAMETERS of a device, because a device uses them without listing them
/// (e.g. LIST_INTERFACES of a device that lists only INTERFACE_LABEL).
/// </summary>
public class TestSupportedParametersExtensionAssumptions
{
    private sealed class Model : IRDMDeviceModel
    {
        private readonly SupportedParameterMetadata[] parameters;
        public Model(RDMDeviceInfo deviceInfo, params ERDM_Parameter[] parameters)
        {
            DeviceInfo = deviceInfo;
            this.parameters = parameters.Select(p => SupportedParameterMetadata.Create(p)).ToArray();
        }
        public IReadOnlyCollection<SupportedParameterMetadata> GetSupportedParameters() => parameters;
        public IReadOnlyCollection<SupportedParameterMetadata> GetSupportedBlueprintModelParameters() => Array.Empty<SupportedParameterMetadata>();
        public IReadOnlyCollection<SupportedParameterMetadata> GetSupportedBlueprintModelPersonalityParameters() => Array.Empty<SupportedParameterMetadata>();
        public IReadOnlyCollection<SupportedParameterMetadata> GetSupportedNonBlueprintParameters() => parameters;
        public IReadOnlyCollection<SupportedParameterMetadata> GetKnownNotSupportedParameters() => Array.Empty<SupportedParameterMetadata>();
        public IReadOnlyCollection<RDMSensorDefinition> GetSensorDefinitions() => Array.Empty<RDMSensorDefinition>();
        public IReadOnlyList<ParameterAnomaly> GetAnomalies() => Array.Empty<ParameterAnomaly>();
        public IReadOnlyDictionary<ERDM_Parameter, object> ParameterValues => new Dictionary<ERDM_Parameter, object>();
        public RDMDeviceInfo DeviceInfo { get; }
        public bool IsDisposing => false;
        public bool IsDisposed => false;
        public bool IsModelOf(UID uid, SubDevice subDevice, RDMDeviceInfo other) => false;
        public void Dispose() { }
#pragma warning disable CS0067 // not raised by this model
        public event EventHandler? Initialized;
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<ParameterValueAddedEventArgs>? ParameterValueAdded;
#pragma warning restore CS0067
    }

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static async Task<ERDM_Parameter[]> added(RDMDeviceInfo deviceInfo, params ERDM_Parameter[] listed)
    {
        ERDM_Parameter[] result = Array.Empty<ERDM_Parameter>();
        var extension = new SupportedParametersExtension();
        var model = new Model(deviceInfo, listed);
        await extension.RegisterAddSupportedParametersHandler(model, parameters =>
        {
            result = parameters;
            return Task.CompletedTask;
        });
        return result;
    }

    [Test]
    public async Task TestAlwaysAssumed()
    {
        var parameters = await added(new RDMDeviceInfo());
        Assert.That(parameters, Is.SupersetOf(new[] { ERDM_Parameter.QUEUED_MESSAGE, ERDM_Parameter.IDENTIFY_DEVICE, ERDM_Parameter.SOFTWARE_VERSION_LABEL, ERDM_Parameter.FACTORY_DEFAULTS }));
        Assert.That(parameters, Has.None.EqualTo(ERDM_Parameter.DMX_START_ADDRESS), "no start address in DEVICE_INFO");

        var listed = await added(new RDMDeviceInfo(), ERDM_Parameter.QUEUED_MESSAGE, ERDM_Parameter.IDENTIFY_DEVICE, ERDM_Parameter.SOFTWARE_VERSION_LABEL, ERDM_Parameter.FACTORY_DEFAULTS);
        Assert.That(listed, Has.None.AnyOf(ERDM_Parameter.QUEUED_MESSAGE, ERDM_Parameter.IDENTIFY_DEVICE, ERDM_Parameter.SOFTWARE_VERSION_LABEL, ERDM_Parameter.FACTORY_DEFAULTS), "listed already");
    }

    [Test]
    public async Task TestFromDeviceInfo()
    {
        var parameters = await added(new RDMDeviceInfo(dmx512StartAddress: 17, dmx512CurrentPersonality: 2, dmx512NumberOfPersonalities: 3));
        Assert.That(parameters, Is.SupersetOf(new[] { ERDM_Parameter.DMX_START_ADDRESS, ERDM_Parameter.DMX_PERSONALITY, ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION }));
    }

    [Test]
    public async Task TestDescriptionsOfTheirParameters()
    {
        var parameters = await added(new RDMDeviceInfo(),
            ERDM_Parameter.CURVE, ERDM_Parameter.OUTPUT_RESPONSE_TIME, ERDM_Parameter.MODULATION_FREQUENCY, ERDM_Parameter.LOCK_STATE,
            ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY);
        Assert.That(parameters, Is.SupersetOf(new[]
        {
            ERDM_Parameter.CURVE_DESCRIPTION, ERDM_Parameter.OUTPUT_RESPONSE_TIME_DESCRIPTION, ERDM_Parameter.MODULATION_FREQUENCY_DESCRIPTION,
            ERDM_Parameter.LOCK_STATE_DESCRIPTION, ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION,
        }));
    }

    [Test]
    public async Task TestTagsInterfacesAndEndpoints()
    {
        var parameters = await added(new RDMDeviceInfo(), ERDM_Parameter.CHECK_TAG, ERDM_Parameter.INTERFACE_LABEL, ERDM_Parameter.ENDPOINT_LABEL);
        Assert.That(parameters, Is.SupersetOf(new[]
        {
            ERDM_Parameter.LIST_TAGS, ERDM_Parameter.ADD_TAG, ERDM_Parameter.REMOVE_TAG, ERDM_Parameter.CLEAR_TAGS,
            ERDM_Parameter.LIST_INTERFACES, ERDM_Parameter.ENDPOINT_LIST,
        }));
        Assert.That(parameters, Has.None.EqualTo(ERDM_Parameter.CHECK_TAG), "listed already");
    }

    [Test]
    public async Task TestManufacturerParameters()
    {
        // a manufacturer PID that looks like an endpoint PID without its leading zero is no endpoint parameter
        var parameters = await added(new RDMDeviceInfo(), (ERDM_Parameter)0x9005);
        Assert.That(parameters, Is.SupersetOf(new[] { ERDM_Parameter.PARAMETER_DESCRIPTION, ERDM_Parameter.METADATA_PARAMETER_VERSION, ERDM_Parameter.METADATA_JSON }));
        Assert.That(parameters, Has.None.EqualTo(ERDM_Parameter.ENDPOINT_LIST));
    }

    [Test]
    public void TestNames()
    {
        var extension = new SupportedParametersExtension();
        Assert.That(extension.TryGetParameterName((ERDM_Parameter)0x8123, out var name), Is.False, "manufacturer parameters are named by their manufacturer");
        Assert.That(name, Is.Null);
        Assert.That(extension.TryGetParameterName(ERDM_Parameter.DEVICE_LABEL, out name), Is.True);
        Assert.That(name, Is.EqualTo("Device Label"));
        Assert.That(extension.TryGetParameterName((ERDM_Parameter)0x0FF0, out name), Is.True, "an ESTA PID without a define");
        Assert.That(name, Is.Not.Empty);
    }
}
