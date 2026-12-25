using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices.Modules;

public class TestEndpointsModlue
{
    private EndpointsMockDevice? generated;
    private EndpointsModule? endpointsModule;

    private static readonly UID CONTROLLER_UID = new UID(0x1fff, 876545);
    private static readonly UID DEVCIE_UID = new UID(9031, 45862713);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }


    [SetUp]
    public void Setup()
    {
        var defines = MetadataFactory.GetMetadataDefineVersions();
        Assert.That(defines, Is.Not.Null);
        generated = new EndpointsMockDevice(DEVCIE_UID);
        endpointsModule = generated.Modules.OfType<EndpointsModule>().FirstOrDefault();
    }
    [TearDown]
    public void TearDown()
    {
        generated?.Dispose();
        generated = null;
        endpointsModule?.Dispose(); // already done by the device, the module is IDisposable
        endpointsModule = null;
    }

    [Test]
    public void TestDisplayName()
    {
        Assert.That(generated, Is.Not.Null);
        var endpointsModule = generated.Modules.OfType<EndpointsModule>().Single();
        Assert.That(endpointsModule, Is.Not.Null);
        Assert.That(endpointsModule.DisplayName, Is.EqualTo("Endpoints"));
    }

    [Test, DependsOnTest(nameof(TestDisplayName))]
    public void TestGetENDPOINT_LIST()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        using (Assert.EnterMultipleScope())
        {
            Assert.That(endpointsModule.Endpoints, Is.Not.Null);
            Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        }
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_LIST,
            SubDevice = SubDevice.Root,
        };
        RDMMessage requestChangede = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_LIST_CHANGE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(requestChangede);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LIST_CHANGE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(uint)));
            Assert.That(response.Value, Is.Zero);
        }

        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LIST));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(40));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointListResponse)));
        }

        var getEndpointListResponse = (GetEndpointListResponse)response.Value;
        Assert.That(getEndpointListResponse.ListChangedNumber, Is.Zero);
        var endpoints = getEndpointListResponse.Endpoints;
        Assert.That(endpoints, Has.Length.EqualTo(12));

        for (int i = 0; i < endpoints.Length; i++)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(endpoints[i].EndpointId, Is.EqualTo(i + 1));
                Assert.That(endpoints[i].EndpointType, Is.EqualTo(ERDM_EndpointType.VIRTUAL));
            }
        }

        endpointsModule.AddEndpoint(new EndpointOutputMock(13, 2));

        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LIST));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(43));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointListResponse)));
        }
        getEndpointListResponse = (GetEndpointListResponse)response.Value;
        Assert.That(getEndpointListResponse.ListChangedNumber, Is.EqualTo(1));
        endpoints = getEndpointListResponse.Endpoints;
        Assert.That(endpoints, Has.Length.EqualTo(13));

        for (int i = 0; i < endpoints.Length; i++)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(endpoints[i].EndpointId, Is.EqualTo(i + 1));
                Assert.That(endpoints[i].EndpointType, Is.EqualTo(ERDM_EndpointType.VIRTUAL));
            }
        }

        endpointsModule.RemoveEndpoint(13);

        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LIST));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(40));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointListResponse)));
        }
        getEndpointListResponse = (GetEndpointListResponse)response.Value;
        Assert.That(getEndpointListResponse.ListChangedNumber, Is.EqualTo(2));
        endpoints = getEndpointListResponse.Endpoints;
        Assert.That(endpoints, Has.Length.EqualTo(12));

        for (int i = 0; i < endpoints.Length; i++)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(endpoints[i].EndpointId, Is.EqualTo(i + 1));
                Assert.That(endpoints[i].EndpointType, Is.EqualTo(ERDM_EndpointType.VIRTUAL));
            }
        }

        response = generated.ProcessRequestMessage_Internal(requestChangede);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LIST_CHANGE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(uint)));
            Assert.That(response.Value, Is.EqualTo(2));
        }

        #endregion

    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_LIST))]
    public void TestGetIDENTIFY_ENDPOINT()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
            Assert.That(endpointsModule.Endpoints, Is.Not.Null);
            Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        }
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.IDENTIFY_ENDPOINT,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(GetSetIdentifyEndpoint)));
        }
        var getSetEndpointLable = (GetSetIdentifyEndpoint)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointLable.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointLable.IdentifyState, Is.False);
        }
        #endregion

        endpointsModule.Endpoints.First(x => x.EndpointId == 1).Identify = true;

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
            Assert.That(response.Value, Is.TypeOf(typeof(GetSetIdentifyEndpoint)));
        }
        getSetEndpointLable = (GetSetIdentifyEndpoint)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointLable.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointLable.IdentifyState, Is.True);
        }
    }

    [Test, DependsOnTest(nameof(TestGetIDENTIFY_ENDPOINT))]
    public void TestGetENDPOINT_TO_UNIVERSE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_TO_UNIVERSE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointToUniverse)));
        var getSetEndpointToUniverse = (GetSetEndpointToUniverse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointToUniverse.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointToUniverse.Universe, Is.EqualTo(1));
        }
        #endregion

        request.ParameterData = Tools.ValueToData((ushort)9);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointToUniverse)));
        getSetEndpointToUniverse = (GetSetEndpointToUniverse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointToUniverse.EndpointId, Is.EqualTo(9));
            Assert.That(getSetEndpointToUniverse.Universe, Is.EqualTo(2));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 9).Universe = 1;

        request.ParameterData = Tools.ValueToData((ushort)9);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointToUniverse)));
        getSetEndpointToUniverse = (GetSetEndpointToUniverse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointToUniverse.EndpointId, Is.EqualTo(9));
            Assert.That(getSetEndpointToUniverse.Universe, Is.EqualTo(1));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 9).Universe = 2;
    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_TO_UNIVERSE))]
    public void TestGetENDPOINT_MODE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_MODE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointMode)));
        var getSetEndpointMode = (GetSetEndpointMode)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointMode.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointMode.EndpointMode, Is.EqualTo(ERDM_EndpointMode.INPUT));
        }
        #endregion

        request.ParameterData = Tools.ValueToData((ushort)9);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointMode)));
        getSetEndpointMode = (GetSetEndpointMode)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointMode.EndpointId, Is.EqualTo(9));
            Assert.That(getSetEndpointMode.EndpointMode, Is.EqualTo(ERDM_EndpointMode.OUTPUT));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 9).Mode = ERDM_EndpointMode.DISABLED;

        request.ParameterData = Tools.ValueToData((ushort)9);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointMode)));
        getSetEndpointMode = (GetSetEndpointMode)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointMode.EndpointId, Is.EqualTo(9));
            Assert.That(getSetEndpointMode.EndpointMode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 9).Mode = ERDM_EndpointMode.OUTPUT;
    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_MODE))]
    public void TestGetENDPOINT_LABEL()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_LABEL,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(23));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointLabel)));
        var getSetEndpointLable = (GetSetEndpointLabel)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointLable.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointLable.EndpointLabel, Is.EqualTo("Test Endpoint Input 1"));
        }
        #endregion

        request.ParameterData = Tools.ValueToData((ushort)4);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(24));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointLabel)));
        getSetEndpointLable = (GetSetEndpointLabel)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointLable.EndpointId, Is.EqualTo(4));
            Assert.That(getSetEndpointLable.EndpointLabel, Is.EqualTo("Test Endpoint Output 4"));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 4).Lable = "Test Endpoint Output 4 renamed";

        request.ParameterData = Tools.ValueToData((ushort)4);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(32));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointLabel)));
        getSetEndpointLable = (GetSetEndpointLabel)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointLable.EndpointId, Is.EqualTo(4));
            Assert.That(getSetEndpointLable.EndpointLabel, Is.EqualTo("Test Endpoint Output 4 renamed"));
        }
    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_LABEL))]
    public void TestGetRDM_TRAFFIC_ENABLE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.RDM_TRAFFIC_ENABLE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointRDMTrafficEnable)));
        var getSetEndpointRDMTrafficEnable = (GetSetEndpointRDMTrafficEnable)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointRDMTrafficEnable.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointRDMTrafficEnable.RDMTrafficEnabled, Is.True);
        }
        #endregion

        endpointsModule.Endpoints.First(x => x.EndpointId == 1).RDMTraffic = false;

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointRDMTrafficEnable)));
        getSetEndpointRDMTrafficEnable = (GetSetEndpointRDMTrafficEnable)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointRDMTrafficEnable.EndpointId, Is.EqualTo(1));
            Assert.That(getSetEndpointRDMTrafficEnable.RDMTrafficEnabled, Is.False);
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 1).RDMTraffic = true;
    }

    [Test, DependsOnTest(nameof(TestGetRDM_TRAFFIC_ENABLE))]
    public void TestGetDISCOVERY_STATE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.DISCOVERY_STATE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)3);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(5));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetDiscoveryStateResponse)));
        var getDiscoveryStateResponse = (GetDiscoveryStateResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getDiscoveryStateResponse.EndpointId, Is.EqualTo(3));
            Assert.That(getDiscoveryStateResponse.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.INCOMPLETE));
            Assert.That(getDiscoveryStateResponse.DeviceCount, Is.Zero);
        }
        #endregion

        endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryState = ERDM_DiscoveryState.FULL;
        endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryStateCount = 4;

        request.ParameterData = Tools.ValueToData((ushort)3);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(5));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetDiscoveryStateResponse)));
        getDiscoveryStateResponse = (GetDiscoveryStateResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getDiscoveryStateResponse.EndpointId, Is.EqualTo(3));
            Assert.That(getDiscoveryStateResponse.DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.FULL));
            Assert.That(getDiscoveryStateResponse.DeviceCount, Is.EqualTo(4));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryState = ERDM_DiscoveryState.INCOMPLETE;
        endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryStateCount = 0;
    }

    [Test, DependsOnTest(nameof(TestGetDISCOVERY_STATE))]
    public void TestGetBACKGROUND_DISCOVERY()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.BACKGROUND_DISCOVERY,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)3);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointBackgroundDiscovery)));
        var getSetEndpointBackgroundDiscovery = (GetSetEndpointBackgroundDiscovery)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointBackgroundDiscovery.EndpointId, Is.EqualTo(3));
            Assert.That(getSetEndpointBackgroundDiscovery.BackgroundDiscovery, Is.False);
        }
        #endregion

        endpointsModule.Endpoints.First(x => x.EndpointId == 3).BackgroundDiscovery = true;

        request.ParameterData = Tools.ValueToData((ushort)3);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(3));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetSetEndpointBackgroundDiscovery)));
        getSetEndpointBackgroundDiscovery = (GetSetEndpointBackgroundDiscovery)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getSetEndpointBackgroundDiscovery.EndpointId, Is.EqualTo(3));
            Assert.That(getSetEndpointBackgroundDiscovery.BackgroundDiscovery, Is.True);
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 3).BackgroundDiscovery = false;
    }

    [Test, DependsOnTest(nameof(TestGetBACKGROUND_DISCOVERY))]
    public void TestGetENDPOINT_TIMING()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_TIMING,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointTimingResponse)));
        var getEndpointTimingResponse = (GetEndpointTimingResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointTimingResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointTimingResponse.TimingId, Is.EqualTo(2));
            Assert.That(getEndpointTimingResponse.Timings, Is.EqualTo(5));
        }
        #endregion

        endpointsModule.Endpoints.First(x => x.EndpointId == 1).Timing = 1;

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(4));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointTimingResponse)));
        getEndpointTimingResponse = (GetEndpointTimingResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointTimingResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointTimingResponse.TimingId, Is.EqualTo(1));
            Assert.That(getEndpointTimingResponse.Timings, Is.EqualTo(5));
        }

        endpointsModule.Endpoints.First(x => x.EndpointId == 1).Timing = 2;
    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_TIMING))]
    public void TestGetENDPOINT_TIMING_DESCRIPTION()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        foreach (var timing in endpointsModule.TimingDescriptions)
        {
            request.ParameterData = Tools.ValueToData(timing.Key);
            response = generated.ProcessRequestMessage_Internal(request);
            Assert.That(response, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
                Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
                Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
                Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING_DESCRIPTION));
                Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
                Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
                Assert.That(response.ParameterData, Has.Length.EqualTo(14));
                Assert.That(response.Value, Is.Not.Null);
            }
            Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointTimingDescriptionResponse)));
            var etEndpointTimingDescriptionResponse = (GetEndpointTimingDescriptionResponse)response.Value;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(etEndpointTimingDescriptionResponse.TimingId, Is.EqualTo(timing.Key));
                Assert.That(etEndpointTimingDescriptionResponse.Description, Is.EqualTo(timing.Value));
            }
        }
        #endregion
    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_TIMING_DESCRIPTION))]
    public void TestGetENDPOINT_RESPONDERS()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_RESPONDERS,
            SubDevice = SubDevice.Root,
        };
        RDMMessage requestChange = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_RESPONDERS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        requestChange.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(requestChange);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(6));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointResponderListChangeResponse)));
        var getEndpointResponderListChangeResponse = (GetEndpointResponderListChangeResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointResponderListChangeResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointResponderListChangeResponse.ListChangeNumber, Is.Zero);
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_RESPONDERS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(6));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointRespondersResponse)));
        var getEndpointRespondersResponse = (GetEndpointRespondersResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointRespondersResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointRespondersResponse.ListChangedNumber, Is.Zero);
            Assert.That(getEndpointRespondersResponse.UIDs, Is.EqualTo(new UID[0]));
        }
        #endregion

        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 1)).AddResponder(new UID(0x123456789ABC));

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_RESPONDERS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(12));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointRespondersResponse)));
        getEndpointRespondersResponse = (GetEndpointRespondersResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointRespondersResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointRespondersResponse.ListChangedNumber, Is.EqualTo(1));
            Assert.That(getEndpointRespondersResponse.UIDs, Is.EqualTo(new UID[] { new UID(0x123456789ABC) }));
        }

        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 1)).RemoveResponder(new UID(0x123456789ABC));

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_RESPONDERS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(6));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointRespondersResponse)));
        getEndpointRespondersResponse = (GetEndpointRespondersResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointRespondersResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointRespondersResponse.ListChangedNumber, Is.EqualTo(2));
            Assert.That(getEndpointRespondersResponse.UIDs, Is.EqualTo(new UID[0]));
        }

        request.ParameterData = Tools.ValueToData((ushort)1);
        response = generated.ProcessRequestMessage_Internal(requestChange);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(6));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetEndpointResponderListChangeResponse)));
        getEndpointResponderListChangeResponse = (GetEndpointResponderListChangeResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getEndpointResponderListChangeResponse.EndpointId, Is.EqualTo(1));
            Assert.That(getEndpointResponderListChangeResponse.ListChangeNumber, Is.EqualTo(2));
        }
    }

    [Test, DependsOnTest(nameof(TestGetENDPOINT_RESPONDERS))]
    public void TestGetBINDING_CONTROL_FIELDS()
    {
        UID uid = new UID(0x123456789ABC);
        UID bindingUid = new UID(0xABCDEF123456);
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.BINDING_CONTROL_FIELDS,
            SubDevice = SubDevice.Root,
        };

        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 6)).SetBindingControlField(uid, 5, bindingUid);

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BINDING_CONTROL_FIELDS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        request.ParameterData = Tools.ValueToData((ushort)6).Concat(Tools.ValueToData(uid)).ToArray();
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BINDING_CONTROL_FIELDS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(16));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetBindingAndControlFieldsResponse)));
        var getBindingAndControlFieldsResponse = (GetBindingAndControlFieldsResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getBindingAndControlFieldsResponse.EndpointId, Is.EqualTo(6));
            Assert.That(getBindingAndControlFieldsResponse.UID, Is.EqualTo(uid));
            Assert.That(getBindingAndControlFieldsResponse.ControlField, Is.EqualTo(5));
            Assert.That(getBindingAndControlFieldsResponse.BindingUID, Is.EqualTo(bindingUid));
        }
        #endregion

        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 6)).SetBindingControlField(uid, 4, bindingUid);

        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BINDING_CONTROL_FIELDS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(16));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetBindingAndControlFieldsResponse)));
        getBindingAndControlFieldsResponse = (GetBindingAndControlFieldsResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getBindingAndControlFieldsResponse.EndpointId, Is.EqualTo(6));
            Assert.That(getBindingAndControlFieldsResponse.UID, Is.EqualTo(uid));
            Assert.That(getBindingAndControlFieldsResponse.ControlField, Is.EqualTo(4));
            Assert.That(getBindingAndControlFieldsResponse.BindingUID, Is.EqualTo(bindingUid));
        }

        // a responder on the endpoint without control fields is answered with zeros
        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 6)).AddResponder(uid);
        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 6)).RemoveBindingControlField(uid);

        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BINDING_CONTROL_FIELDS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(16));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetBindingAndControlFieldsResponse)));
        getBindingAndControlFieldsResponse = (GetBindingAndControlFieldsResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getBindingAndControlFieldsResponse.EndpointId, Is.EqualTo(6));
            Assert.That(getBindingAndControlFieldsResponse.UID, Is.EqualTo(uid));
            Assert.That(getBindingAndControlFieldsResponse.ControlField, Is.Zero);
            Assert.That(getBindingAndControlFieldsResponse.BindingUID, Is.EqualTo(UID.Empty));
        }

        // E1.37-7 6.14: a UID that does not exist for that endpoint
        ((EndpointMock)endpointsModule.Endpoints.First(endpoint => endpoint.EndpointId == 6)).RemoveResponder(uid);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.UNKNOWN_UID));


        request.ParameterData = Tools.ValueToData((ushort)60).Concat(Tools.ValueToData(uid)).ToArray();
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BINDING_CONTROL_FIELDS));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
            Assert.That(response.Value, Is.Null);
        }
    }

    [Test, DependsOnTest(nameof(TestGetBINDING_CONTROL_FIELDS))]
    public void TestGetBACKGROUND_QUEUED_STATUS_POLICY()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetBackgroundQueuedStatusPolicyResponse)));
        var getBackgroundQueuedStatusPolicyResponse = (GetBackgroundQueuedStatusPolicyResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getBackgroundQueuedStatusPolicyResponse.PolicyId, Is.EqualTo(1));
            Assert.That(getBackgroundQueuedStatusPolicyResponse.Policies, Is.EqualTo(5));
        }
        #endregion

        endpointsModule.BackgroundQueuedStatusPolicy = 2;

        request.ParameterData = Array.Empty<byte>(); // GET has no Parameter Data (E1.37-7)
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null);
        }
        Assert.That(response.Value, Is.TypeOf(typeof(GetBackgroundQueuedStatusPolicyResponse)));
        getBackgroundQueuedStatusPolicyResponse = (GetBackgroundQueuedStatusPolicyResponse)response.Value;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(getBackgroundQueuedStatusPolicyResponse.PolicyId, Is.EqualTo(2));
            Assert.That(getBackgroundQueuedStatusPolicyResponse.Policies, Is.EqualTo(5));
        }

        endpointsModule.BackgroundQueuedStatusPolicy = 1;
    }

    [Test, DependsOnTest(nameof(TestGetBACKGROUND_QUEUED_STATUS_POLICY))]
    public void TestGetBACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
        }

        foreach (var timing in endpointsModule.BackgroundQueuedStatusPolicyDescriptions)
        {
            request.ParameterData = Tools.ValueToData(timing.Key);
            response = generated.ProcessRequestMessage_Internal(request);
            Assert.That(response, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Command, Is.EqualTo(ERDM_Command.GET_COMMAND | ERDM_Command.RESPONSE));
                Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
                Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
                Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION));
                Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
                Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
                Assert.That(response.ParameterData, Has.Length.EqualTo(14));
                Assert.That(response.Value, Is.Not.Null);
            }
            Assert.That(response.Value, Is.TypeOf(typeof(GetBackgroundQueuedStatusPolicyDescriptionResponse)));
            var getBackgroundQueuedStatusPolicyDescriptionResponse = (GetBackgroundQueuedStatusPolicyDescriptionResponse)response.Value;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(getBackgroundQueuedStatusPolicyDescriptionResponse.PolicyId, Is.EqualTo(timing.Key));
                Assert.That(getBackgroundQueuedStatusPolicyDescriptionResponse.Description, Is.EqualTo(timing.Value));
            }
        }
        #endregion
    }


    [Test, DependsOnTest(nameof(TestGetBACKGROUND_QUEUED_STATUS_POLICY_DESCRIPTION))]
    public void TestSetIDENTIFY_ENDPOINT()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.IDENTIFY_ENDPOINT,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Identify, Is.False);
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 1).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.Identify))
                changed = true;
        };

        var payload = new GetSetIdentifyEndpoint(1, true);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Identify, Is.True);
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new GetSetIdentifyEndpoint(1, false);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Identify, Is.False);
            Assert.That(changed, Is.True);
        }

        payload = new GetSetIdentifyEndpoint(20, false);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new GetSetIdentifyEndpoint(1, false);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.IDENTIFY_ENDPOINT));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetIDENTIFY_ENDPOINT))]
    public void TestSetENDPOINT_TO_UNIVERSE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_TO_UNIVERSE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Universe, Is.EqualTo(1));
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 1).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.Universe))
                changed = true;
        };

        var payload = new GetSetEndpointToUniverse(1, 99);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Universe, Is.EqualTo(99));
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new GetSetEndpointToUniverse(1, 1);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Universe, Is.EqualTo(1));
            Assert.That(changed, Is.True);
        }

        payload = new GetSetEndpointToUniverse(20, 1);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new GetSetEndpointToUniverse(1, 1);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TO_UNIVERSE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetENDPOINT_TO_UNIVERSE))]
    public void TestSetENDPOINT_MODE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_MODE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Mode, Is.EqualTo(ERDM_EndpointMode.INPUT));
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 1).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.Mode))
                changed = true;
        };

        var payload = new GetSetEndpointMode(1, ERDM_EndpointMode.DISABLED);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Mode, Is.EqualTo(ERDM_EndpointMode.DISABLED));
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new GetSetEndpointMode(1, ERDM_EndpointMode.INPUT);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Mode, Is.EqualTo(ERDM_EndpointMode.INPUT));
            Assert.That(changed, Is.True);
        }

        payload = new GetSetEndpointMode(20, ERDM_EndpointMode.INPUT);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new GetSetEndpointMode(1, ERDM_EndpointMode.INPUT);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_MODE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetENDPOINT_MODE))]
    public void TestSetENDPOINT_LABEL()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_LABEL,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Lable, Is.EqualTo("Test Endpoint Input 1"));
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 1).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.Lable))
                changed = true;
        };

        var payload = new GetSetEndpointLabel(1, "Test Endpoint Input 1 renamed");

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Lable, Is.EqualTo("Test Endpoint Input 1 renamed"));
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new GetSetEndpointLabel(1, "Test Endpoint Input 1");

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Lable, Is.EqualTo("Test Endpoint Input 1"));
            Assert.That(changed, Is.True);
        }

        payload = new GetSetEndpointLabel(20, "Test Endpoint Input 20");

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new GetSetEndpointLabel(1, "Test Endpoint Input 1");
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_LABEL));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetENDPOINT_LABEL))]
    public void TestSetRDM_TRAFFIC_ENABLE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.RDM_TRAFFIC_ENABLE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).RDMTraffic, Is.True);
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 1).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.RDMTraffic))
                changed = true;
        };

        var payload = new GetSetEndpointRDMTrafficEnable(1, false);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).RDMTraffic, Is.False);
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new GetSetEndpointRDMTrafficEnable(1, true);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).RDMTraffic, Is.True);
            Assert.That(changed, Is.True);
        }

        payload = new GetSetEndpointRDMTrafficEnable(20, true);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new GetSetEndpointRDMTrafficEnable(1, true);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.RDM_TRAFFIC_ENABLE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetRDM_TRAFFIC_ENABLE))]
    public void TestSetDISCOVERY_STATE()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.DISCOVERY_STATE,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.INCOMPLETE));
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 3).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.DiscoveryState))
                changed = true;
        };

        var payload = new SetDiscoveryStateRequest(3, ERDM_DiscoveryState.FULL);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            // the simulated discovery ends at once (E1.37-7 6.8): not active, with the number of responders found
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryStateCount, Is.Zero);
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new SetDiscoveryStateRequest(3, ERDM_DiscoveryState.NOT_ACTIVE);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).DiscoveryState, Is.EqualTo(ERDM_DiscoveryState.NOT_ACTIVE));
            Assert.That(changed, Is.False, "it was not active");
        }

        // E1.37-7 6.8: DISCOVERY_INCOMPLETE can not be set
        payload = new SetDiscoveryStateRequest(3, ERDM_DiscoveryState.INCOMPLETE);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ACTION_NOT_SUPPORTED));

        // E1.37-7 6.8: no discovery on an endpoint in Input Mode
        payload = new SetDiscoveryStateRequest(1, ERDM_DiscoveryState.FULL);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.INVALID_ENDPOINT_MODE));

        payload = new SetDiscoveryStateRequest(20, ERDM_DiscoveryState.FULL);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new SetDiscoveryStateRequest(3, ERDM_DiscoveryState.FULL);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.DISCOVERY_STATE));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetDISCOVERY_STATE))]
    public void TestSetBACKGROUND_DISCOVERY()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.BACKGROUND_DISCOVERY,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);

            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).BackgroundDiscovery, Is.False);
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 3).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.BackgroundDiscovery))
                changed = true;
        };

        var payload = new GetSetEndpointBackgroundDiscovery(3, true);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).BackgroundDiscovery, Is.True);
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new GetSetEndpointBackgroundDiscovery(3, false);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 3).BackgroundDiscovery, Is.False);
            Assert.That(changed, Is.True);
        }

        payload = new GetSetEndpointBackgroundDiscovery(20, false);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new GetSetEndpointBackgroundDiscovery(3, false);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_DISCOVERY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetBACKGROUND_DISCOVERY))]
    public void TestSetENDPOINT_TIMING()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.ENDPOINT_TIMING,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Timing, Is.EqualTo(2));
        }

        bool changed = false;
        endpointsModule.Endpoints.First(x => x.EndpointId == 1).PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Endpoint.Timing))
                changed = true;
        };

        var payload = new SetEndpointTimingRequest(1, 4);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Timing, Is.EqualTo(4));
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = new SetEndpointTimingRequest(1, 2);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(2));
            Assert.That(response.Value, Is.Not.Null, "the Endpoint ID");
            Assert.That(endpointsModule.Endpoints.First(x => x.EndpointId == 1).Timing, Is.EqualTo(2));
            Assert.That(changed, Is.True);
        }

        payload = new SetEndpointTimingRequest(20, 3);

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.ENDPOINT_NUMBER_INVALID));
        }

        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        payload = new SetEndpointTimingRequest(1, 2);
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.ENDPOINT_TIMING));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    [Test, DependsOnTest(nameof(TestSetENDPOINT_TIMING))]
    public void TestSetBACKGROUND_QUEUED_STATUS_POLICY()
    {
        #region Test Basic (Empty)
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generated, Is.Not.Null);
            Assert.That(endpointsModule, Is.Not.Null);
        }
        Assert.That(endpointsModule.Endpoints, Is.Not.Null);
        Assert.That(endpointsModule.Endpoints, Has.Count.Not.EqualTo(0));
        RDMMessage request = new RDMMessage()
        {
            Command = ERDM_Command.SET_COMMAND,
            DestUID = DEVCIE_UID,
            SourceUID = CONTROLLER_UID,
            Parameter = ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY,
            SubDevice = SubDevice.Root,
        };

        RDMMessage? response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.FORMAT_ERROR));
            Assert.That(response.Value, Is.Null);
            Assert.That(endpointsModule.BackgroundQueuedStatusPolicy, Is.EqualTo(1));
        }

        bool changed = false;
        endpointsModule.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(EndpointsModule.BackgroundQueuedStatusPolicy))
                changed = true;
        };

        var payload = (byte)3;

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));
            Assert.That(response.Value, Is.Null);
            Assert.That(endpointsModule.BackgroundQueuedStatusPolicy, Is.EqualTo(3));
            Assert.That(changed, Is.True);
        }
        #endregion

        changed = false;
        payload = (byte)1;

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.ParameterData, Has.Length.EqualTo(0));
            Assert.That(response.Value, Is.Null);
            Assert.That(endpointsModule.BackgroundQueuedStatusPolicy, Is.EqualTo(1));
            Assert.That(changed, Is.True);
        }

        payload = (byte)100;

        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.DestUID, Is.EqualTo(CONTROLLER_UID));
            Assert.That(response.SourceUID, Is.EqualTo(DEVCIE_UID));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.DATA_OUT_OF_RANGE));
        }



        payload = (byte)1;
        request.SourceUID = new UID(0xeeee, 0xf0f0f0f0); //Hardware Failure trigger
        request.ParameterData = Tools.ValueToData(payload);
        response = generated.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND | ERDM_Command.RESPONSE));
            Assert.That(response.Parameter, Is.EqualTo(ERDM_Parameter.BACKGROUND_QUEUED_STATUS_POLICY));
            Assert.That(response.SubDevice, Is.EqualTo(SubDevice.Root));
            Assert.That(response.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.HARDWARE_FAULT));
        }
    }

    class EndpointsMockDevice : MockGeneratedDevice1
    {
        public EndpointsMockDevice(UID uid) : base(uid, new IModule[] { new EndpointsModule(
            1,
            getPolicys(),
            getTimings(),
            new Endpoint[] {
                new EndpointInputMock(1, 1),
                new EndpointInputMock(2, 2),
                new EndpointOutputMock(3, 1),
                new EndpointOutputMock(4, 1),
                new EndpointOutputMock(5, 1),
                new EndpointOutputMock(6, 1),
                new EndpointOutputMock(7, 1),
                new EndpointOutputMock(8, 2),
                new EndpointOutputMock(9, 2),
                new EndpointOutputMock(10, 2),
                new EndpointOutputMock(11, 2),
                new EndpointOutputMock(12, 2)
            }) })
        {
        }

        private static IDictionary<byte, string> getPolicys()
        {
            var dict = new Dictionary<byte, string>();
            dict.Add(1, "Test Policy 1");
            dict.Add(2, "Test Policy 2");
            dict.Add(3, "Test Policy 3");
            dict.Add(4, "Test Policy 4");
            dict.Add(5, "Test Policy 5");
            return dict;
        }
        private static IDictionary<byte, string> getTimings()
        {
            var dict = new Dictionary<byte, string>();
            dict.Add(1, "Test Timing 1");
            dict.Add(2, "Test Timing 2");
            dict.Add(3, "Test Timing 3");
            dict.Add(4, "Test Timing 4");
            dict.Add(5, "Test Timing 5");
            return dict;
        }
    }
    class EndpointMock : Endpoint
    {
        public EndpointMock(ushort endpointId, ushort universe)
            : base(endpointId, ERDM_EndpointType.VIRTUAL)
        {
            this.Universe = universe;
            base.RDMTraffic = true;
        }

        public new void AddResponder(UID uid)
        {
            base.AddResponder(uid);
        }
        public new void RemoveResponder(UID uid)
        {
            base.RemoveResponder(uid);
        }


        public new void SetBindingControlField(UID uid, ushort controlField, UID bindingUid)
        {
            base.SetBindingControlField(uid, controlField, bindingUid);
        }
        public new void RemoveBindingControlField(UID uid)
        {
            base.RemoveBindingControlField(uid);
        }
    }
    class EndpointInputMock : EndpointMock
    {
        public EndpointInputMock(ushort endpointId, ushort universe)
            : base(endpointId, universe)
        {
            this.Mode = ERDM_EndpointMode.INPUT;
            base.Lable = $"Test Endpoint Input {endpointId}";
            base.Timing = 2;
            base.Identify = false;
            base.DiscoveryState = ERDM_DiscoveryState.INCOMPLETE;
            base.BackgroundDiscovery = false;
        }
    }
    class EndpointOutputMock : EndpointMock
    {
        public EndpointOutputMock(ushort endpointId, ushort universe)
            : base(endpointId, universe)
        {
            this.Mode = ERDM_EndpointMode.OUTPUT;
            base.Lable = $"Test Endpoint Output {endpointId}"; ;
            base.Timing = 3;
            // discovery is only available on an endpoint that is not in Input Mode (E1.37-7 6.8, 6.9)
            base.DiscoveryState = ERDM_DiscoveryState.INCOMPLETE;
            base.BackgroundDiscovery = false;
        }
    }
}