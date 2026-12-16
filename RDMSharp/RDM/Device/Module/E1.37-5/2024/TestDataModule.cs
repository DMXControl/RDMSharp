using RDMSharp.PayloadObject;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// TEST_DATA (E1.37-5): tests the RDM line. A GET asks for a test pattern of a given length, a SET sends data that the device sends back.
/// </summary>
public sealed class TestDataModule : AbstractParameterIDModule
{
    private const string _moduleName = "TestData";
    private const string _moduleDisplayName = "Test Data";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.TEST_DATA };

    /// <summary>The longest pattern a GET can ask for.</summary>
    public const ushort MAX_PATTERN_LENGTH = 4096;
    /// <summary>The most data a SET can send (one RDM message).</summary>
    public const int MAX_LOOPBACK_LENGTH = 231;

    public override string DisplayName => _moduleDisplayName;

    public TestDataModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    public TestDataModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    /// <summary>The pattern of <paramref name="length"/> bytes: counting up from 0, after 0xFF again from 0.</summary>
    public static byte[] Pattern(int length) => Enumerable.Range(0, Math.Max(0, length)).Select(i => (byte)i).ToArray();

    /// <summary>Asks for a pattern of <paramref name="length"/> bytes; <c>null</c> if the device does not answer it (e.g. a NACK).</summary>
    public async Task<byte[]> RequestPattern(ushort length)
    {
        if (ParentRemoteDevice is null)
            return null;
        var answer = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.TEST_DATA, length);
        return answer as byte[] ?? (answer is null ? null : Array.Empty<byte>());
    }

    /// <summary>Sends <paramref name="data"/> and returns what the device sent back; <c>null</c> if it does not answer it (e.g. a NACK).</summary>
    public async Task<byte[]> Loopback(byte[] data)
    {
        if (ParentRemoteDevice is null)
            return null;
        if (data is null || data.Length > MAX_LOOPBACK_LENGTH)
            throw new ArgumentOutOfRangeException(nameof(data), $"at most {MAX_LOOPBACK_LENGTH} bytes");
        var answer = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.SET_COMMAND, ERDM_Parameter.TEST_DATA, data);
        return answer as byte[] ?? (answer is null ? null : Array.Empty<byte>());
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.TEST_DATA && (command == ERDM_Command.GET_COMMAND || command == ERDM_Command.SET_COMMAND))
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.TEST_DATA && message.Command == ERDM_Command.GET_COMMAND)
        {
            if (message.PDL != 2 || message.Value is not ushort length)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            // the answer of a GET is one message: a longer pattern than fits is not answered here
            if (length > MAX_LOOPBACK_LENGTH)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            var answer = response(message);
            answer.ParameterData = Pattern(length);
            return answer;
        }
        if (message.Parameter == ERDM_Parameter.TEST_DATA && message.Command == ERDM_Command.SET_COMMAND)
        {
            var answer = response(message);
            answer.ParameterData = message.ParameterData ?? Array.Empty<byte>();
            return answer;
        }
        return base.handleRequest(message);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.SourceUID = request.DestUID;
        message.DestUID = request.SourceUID;
        message.SubDevice = request.SubDevice;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        message.Parameter = request.Parameter;
        return message;
    }
}
