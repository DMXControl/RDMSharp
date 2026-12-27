using RDMSharp.Metadata;
using RDMSharp.RDM.Device;

namespace RDMSharpTests.Devices;

/// <summary>
/// The requests sent to a device are kept for the device (all its parameters) and for each parameter; both keep more than the last few.
/// </summary>
public class TestDeviceRequestResponseHistory
{
    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>A helper whose devices answer every request with an empty ACK.</summary>
    private static AsyncRDMRequestHelper answering()
    {
        AsyncRDMRequestHelper? helper = null;
        helper = new AsyncRDMRequestHelper(async message =>
        {
            var response = new RDMMessage()
            {
                Command = message.Command | ERDM_Command.RESPONSE,
                DestUID = message.SourceUID,
                SourceUID = message.DestUID,
                Parameter = message.Parameter,
                SubDevice = message.SubDevice,
                TransactionCounter = message.TransactionCounter,
                ParameterData = Array.Empty<byte>()
            };
            response.PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK;
            await Task.Delay(2);
            helper?.ReceiveMessage(response);
        });
        return helper;
    }

    private static PeerToPeerProcess newGet(UID uid, ERDM_Parameter parameter)
        => new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, SubDevice.Root, new ParameterBag(parameter));

    [Test, MaxTime(20000)]
    public async Task TestAllRequestsOfADeviceAreKeptInTheirOrder()
    {
        var uid = new UID(0x7FF4, 0x00000001);
        var other = new UID(0x7FF4, 0x00000002);
        var added = new List<RequestResponseHistoryEntry>();
        EventHandler<RequestResponseHistoryEntry> handler = (_, e) => { lock (added) added.Add(e); };
        RDMSharp.RDMSharp.Instance.RequestResponseHistoryAdded += handler;
        try
        {
            using var helper = answering();
            await newGet(uid, ERDM_Parameter.DEVICE_LABEL).Run(helper);
            await newGet(other, ERDM_Parameter.DEVICE_LABEL).Run(helper);
            await newGet(uid, ERDM_Parameter.IDENTIFY_DEVICE).Run(helper);
        }
        finally
        {
            RDMSharp.RDMSharp.Instance.RequestResponseHistoryAdded -= handler;
        }

        var history = RDMSharp.RDMSharp.Instance.GetRequestResponseHistory(uid);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Select(e => e.Request.Parameter), Is.EqualTo(new[] { ERDM_Parameter.DEVICE_LABEL, ERDM_Parameter.IDENTIFY_DEVICE }), "all parameters, in their order");
            Assert.That(history.All(e => e.Response is not null), Is.True, "with their answers");
            Assert.That(RDMSharp.RDMSharp.Instance.GetRequestResponseHistory(other), Has.Count.EqualTo(1), "the other device has its own");
            Assert.That(RDMSharp.RDMSharp.Instance.GetRequestResponseHistory(new UID(0x7FF4, 0x00000003)), Is.Empty);
            Assert.That(added.Count(e => e.Request.DestUID == uid), Is.EqualTo(2), "each request is told");
        }
    }

    [Test, MaxTime(20000)]
    public async Task TestTheOldestRequestsOfADeviceGoFirst()
    {
        var uid = new UID(0x7FF4, 0x00000011);
        int max = RDMSharp.RDMSharp.MaxRequestResponseHistoryPerDevice;
        RDMSharp.RDMSharp.MaxRequestResponseHistoryPerDevice = 3;
        try
        {
            using var helper = answering();
            var parameters = new[] { ERDM_Parameter.DEVICE_LABEL, ERDM_Parameter.IDENTIFY_DEVICE, ERDM_Parameter.DMX_START_ADDRESS, ERDM_Parameter.DEVICE_INFO, ERDM_Parameter.SOFTWARE_VERSION_LABEL };
            foreach (var parameter in parameters)
                await newGet(uid, parameter).Run(helper);

            Assert.That(RDMSharp.RDMSharp.Instance.GetRequestResponseHistory(uid).Select(e => e.Request.Parameter), Is.EqualTo(parameters.Skip(2)));
        }
        finally
        {
            RDMSharp.RDMSharp.MaxRequestResponseHistoryPerDevice = max;
        }
    }

    [Test, MaxTime(30000)]
    public async Task TestAParameterKeepsMoreThanItsLastTwentyRequests()
    {
        var uid = new UID(0x7FF4, 0x00000021);
        var metadata = new ParameterMetadata(ERDM_Parameter.DEVICE_LABEL);
        int told = 0;
        metadata.OnRequestResponseHistoryAdded += (_, _) => Interlocked.Increment(ref told);
        using var helper = answering();
        for (int i = 0; i < 30; i++)
        {
            var process = newGet(uid, ERDM_Parameter.DEVICE_LABEL);
            metadata.AddPeerToPeerProcess(process);
            await process.Run(helper);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(metadata.RequestResponseHistory, Has.Count.EqualTo(30));
            Assert.That(told, Is.EqualTo(30));
            Assert.That(metadata.PeerToPeerProcesses, Is.Empty, "the processes that are done are let go");
        }
    }
}
