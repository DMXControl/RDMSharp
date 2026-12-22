using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests;

[SetUpFixture]
public class GlobalTestSetup
{
    private readonly ConcurrentDictionary<long, RDMMessage> identifyer = new ConcurrentDictionary<long, RDMMessage>();
    private readonly Random rnd = new Random();
    public static bool ImitateRealConditions { get; set; } = false; // Set to false to use the Mock SendReceivePipeline
    /// <summary>
    /// A request this returns true for is not answered at all, like a device that is silent for this parameter or too busy to answer
    /// (retries of the request are dropped as well). Tests that set it have to reset it to null.
    /// </summary>
    /// <remarks>
    /// Tests run in parallel: every test that sets it adds its own filter (each sees every request, a request is dropped if one of
    /// them says so), null removes the filter of the same test.
    /// </remarks>
    public static Func<RDMMessage, bool>? DropRequest
    {
        get => dropRequest;
        set
        {
            // the test that sets it (the same in its SetUp, the test itself and its TearDown)
            string test = TestContext.CurrentContext?.Test?.ID ?? string.Empty;
            if (value is null)
                dropRequests.TryRemove(test, out _);
            else
                dropRequests[test] = value;
        }
    }
    private static readonly ConcurrentDictionary<string, Func<RDMMessage, bool>> dropRequests = new ConcurrentDictionary<string, Func<RDMMessage, bool>>();
    private static bool dropRequest(RDMMessage message)
    {
        bool drop = false;
        // every filter sees the request: some only record what was asked
        foreach (var filter in dropRequests.Values)
            drop |= filter(message);
        return drop;
    }
    [OneTimeSetUp]
    public async Task GlobalSetUp()
    {
        //Logging.LoggerFactory = LoggerFactory.Create(builder =>
        //{
        //    builder
        //        .ClearProviders()
        //        .AddConsole(options => { options.TimestampFormat = "[HH:mm:ss.fff] "; })
        //        .SetMinimumLevel(LogLevel.Trace);
        //});
        GlobalTimers.Instance.InternalAllTimersToTestSpeed();
        await RDMSharp.RDMSharp.Initialize(new UID(), async (rdmMessage) =>
        {
            await SendRDMMessage(rdmMessage);
        });
        SendReceivePipelineImitateRealConditions.RDMMessageReceivedResponse += (sender, data) =>
        {
            if (!ImitateRealConditions)
                return;
            if (data == null)
                return;
            RDMMessage rdmMessage = new RDMMessage(data);
            if (rdmMessage == null)
                return;

            RDMSharp.RDMSharp.Instance.ResponseReceived(rdmMessage);
        };
        SendReceivePipelineImitateRealConditions.RDMMessageReceivedRequest += async (sender, rdmMessage) =>
        {
            if (!ImitateRealConditions)
                return;
            if (rdmMessage == null)
                return;

            if (RDMSharp.RDMSharp.Instance.RequestReceived(rdmMessage, out RDMMessage response))
                await SendRDMMessage(response);
        };
        SendReceivePipeline.RDMMessageReceived += (sender, tuple) =>
        {
            if (ImitateRealConditions)
                return;
            if (tuple == null)
                return;
            RDMMessage rdmMessage = tuple.Item2;
            if (rdmMessage == null)
                return;
            if (rdmMessage.Command.HasFlag(ERDM_Command.RESPONSE))
                RDMSharp.RDMSharp.Instance.ResponseReceived(rdmMessage);
            else
            {
                if (DropRequest?.Invoke(rdmMessage) == true)
                    return;
                if (RDMSharp.RDMSharp.Instance.RequestReceived(rdmMessage, out RDMMessage response))
                    _ = SendRDMMessage(response);
            }
        };
    }

    private async Task SendRDMMessage(RDMMessage rdmMessage)
    {
        await Task.CompletedTask;
        if (ImitateRealConditions)
            _ = SendReceivePipelineImitateRealConditions.RDMMessageSend(rdmMessage); // in this case as responder we don't wait for comlpletion of the send, we just send it and forget it
        else
        {
            long i = rnd.Next(); // Generate a random identifier for the message
            SendReceivePipeline.RDMMessageSend(i, rdmMessage);
        }
    }

    [OneTimeTearDown]
    public void GlobalTearDown()
    {
        // Wird einmal nach allen Tests ausgeführt
        Console.WriteLine("Global TearDown läuft");
    }
    public static bool IsRunningOnGitHubActions()
    {
        return Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
    }
}
