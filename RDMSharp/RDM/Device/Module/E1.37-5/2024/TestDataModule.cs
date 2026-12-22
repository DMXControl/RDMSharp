using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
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

    /// <summary>The pages of a long pattern a controller has not read yet (it repeats the same GET for each of them).</summary>
    private sealed class Transaction
    {
        public readonly ushort Length;
        public readonly ConcurrentQueue<byte[]> Pages = new ConcurrentQueue<byte[]>();
        public readonly DateTime Created = DateTime.UtcNow;
        public Transaction(ushort length)
        {
            Length = length;
            foreach (var page in Pattern(length).Chunk(MAX_LOOPBACK_LENGTH))
                Pages.Enqueue(page);
        }
        public bool IsStale => (DateTime.UtcNow - Created) > TimeSpan.FromSeconds(5);
    }
    // per controller and length: another request of the same controller meanwhile (e.g. a short pattern) does not disturb the pages
    private readonly ConcurrentDictionary<(UID, ushort), Transaction> transactions = new ConcurrentDictionary<(UID, ushort), Transaction>();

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
            // E1.37-5 4.8: up to 4096 bytes, a pattern longer than one message is sent with ACK_OVERFLOW
            if (length > MAX_PATTERN_LENGTH)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            var answer = response(message);
            if (length <= MAX_LOOPBACK_LENGTH)
            {
                answer.ParameterData = Pattern(length);
                return answer;
            }
            var key = (message.SourceUID, length);
            foreach (var stale in transactions.Where(t => t.Value.IsStale).ToArray())
                transactions.TryRemove(stale.Key, out _);
            var transaction = transactions.GetOrAdd(key, _ => new Transaction(length));
            transaction.Pages.TryDequeue(out byte[] page);
            answer.ParameterData = page ?? Array.Empty<byte>();
            if (!transaction.Pages.IsEmpty)
                answer.PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK_OVERFLOW;
            else
                transactions.TryRemove(key, out _);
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
