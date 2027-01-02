using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using RDMSharpTests.RDM.Devices.Modules;

namespace RDMSharpTests.Devices;

/// <summary>
/// A device tells each status message only once. None may get lost: not in an answer of several parts (ACK_OVERFLOW), and not to a remote
/// device that was disposed and still asks.
/// </summary>
[NonParallelizable]
public class TestStatusMessagesAreNotLost
{
    private static readonly UID CONTROLLER = new UID(0x1fff, 0x00004711);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [TearDown]
    public void TearDown() => GlobalTestSetup.DropRequest = null;

    /// <summary>While the parts of the status messages are fetched, other values change: they wait until all parts are told.</summary>
    [Test]
    public void TestQueuedChangeDoesNotEndTheStatusMessages()
    {
        var uid = new UID(0x7B8C, 0x0001);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var module = generated.Modules.OfType<StatusMessagesModule>().Single();
        for (int i = 0; i < 20 && queued(generated) is { ParameterData.Length: > 0 }; i++) { } // the device knows the controller, nothing waits

        for (ushort subDevice = 1; subDevice <= 60; subDevice++)
            module.AddStatusMessage(new RDMStatusMessage(subDevice, ERDM_Status.ADVISORY, ERDM_StatusMessage.WATTS, 1));
        generated.DMXAddress = 77;

        var entries = new List<RDMStatusMessage>();
        var parameters = new List<ERDM_Parameter>();
        RDMMessage answer;
        bool more = false;
        for (int i = 0; i < 20 && entries.Count < 60; i++)
        {
            answer = queued(generated);
            Assert.That(answer.ResponseType, Is.Not.EqualTo(ERDM_ResponseType.NACK_REASON), $"request {i}: {answer.Parameter} {answer.NackReason}");
            if (more)
                Assert.That(answer.Parameter, Is.EqualTo(ERDM_Parameter.STATUS_MESSAGES), "the next part of the same answer");
            parameters.Add(answer.Parameter);
            more = answer.ResponseType == ERDM_ResponseType.ACK_OVERFLOW;
            if (answer.Parameter == ERDM_Parameter.STATUS_MESSAGES && answer.ParameterData.Length > 0)
                entries.AddRange((RDMStatusMessage[])answer.Value);
            generated.DMXAddress = (ushort)(100 + i); // changes in between
        }
        Assert.That(entries.Select(e => e.SubDeviceId).Distinct().Count(), Is.EqualTo(60), string.Join(", ", parameters));
    }

    /// <summary>Messages are added while the device tells the ones it has.</summary>
    [Test, MaxTime(60000)]
    public async Task TestMessagesAddedWhileTheyAreTold()
    {
        var uid = new UID(0x7B8C, 0x0004);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var module = generated.Modules.OfType<StatusMessagesModule>().Single();
        const int count = 500;
        var adding = Task.Run(() =>
        {
            for (ushort subDevice = 1; subDevice <= count; subDevice++)
                module.AddStatusMessage(new RDMStatusMessage(subDevice, ERDM_Status.ADVISORY, ERDM_StatusMessage.WATTS, 1));
        });
        var entries = new HashSet<ushort>();
        for (int empty = 0; empty < 20;)
        {
            bool ended = adding.IsCompleted;
            var answer = queued(generated);
            Assert.That(answer.ResponseType, Is.Not.EqualTo(ERDM_ResponseType.NACK_REASON), $"{answer.Parameter} {answer.NackReason}");
            if (answer.Parameter == ERDM_Parameter.STATUS_MESSAGES && answer.ParameterData.Length > 0)
                foreach (var message in (RDMStatusMessage[])answer.Value)
                    entries.Add(message.SubDeviceId);
            else if (ended)
                empty++;
        }
        await adding;
        Assert.That(entries, Has.Count.EqualTo(count));
    }

    /// <summary>A parameter is marked to be read again while a request for it is under way: its answer can be older, it is read once more.</summary>
    [Test, MaxTime(30000)]
    public async Task TestRefreshWhileTheParameterIsRead()
    {
        var uid = new UID(0x7B8C, 0x0005);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new FactoryDefaultsModule());
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);

        var timers = GlobalTimers.Instance;
        var (update, limit, interval) = (timers.NonQueuedUpdateTime, timers.ParameterUpdateTimeLimit, timers.ParameterUpdateTimerInterval);
        try
        {
            (timers.NonQueuedUpdateTime, timers.ParameterUpdateTimeLimit, timers.ParameterUpdateTimerInterval) = (600000, -1, 600000);
            await Task.Delay(300);
            int requests = 0;
            GlobalTestSetup.DropRequest = message =>
            {
                if (message.DestUID == uid && message.Parameter == ERDM_Parameter.FACTORY_DEFAULTS && Interlocked.Increment(ref requests) == 1)
                    remote.RefreshSoon(ERDM_Parameter.FACTORY_DEFAULTS);
                return false;
            };
            remote.RefreshSoon(ERDM_Parameter.FACTORY_DEFAULTS);
            await Wait.UntilAsync(() => Volatile.Read(ref requests) >= 2, 3000);
            await Task.Delay(300);
            Assert.That(Volatile.Read(ref requests), Is.EqualTo(2));
        }
        finally
        {
            (timers.NonQueuedUpdateTime, timers.ParameterUpdateTimeLimit, timers.ParameterUpdateTimerInterval) = (update, limit, interval);
        }
    }

    /// <summary>The device breaks off after the first part (a NACK): the messages of the parts that came are kept.</summary>
    [Test, MaxTime(20000)]
    public async Task TestPartsBeforeANackAreKept()
    {
        var uid = new UID(0x7B8C, 0x0002);
        var first = Enumerable.Range(1, 25).Select(i => new RDMStatusMessage((ushort)i, ERDM_Status.ADVISORY, ERDM_StatusMessage.WATTS, 1)).ToArray();
        int count = 0;
        AsyncRDMRequestHelper? helper = null;
        helper = new AsyncRDMRequestHelper(message =>
        {
            var response = ++count == 1
                ? new RDMMessage
                {
                    Parameter = ERDM_Parameter.STATUS_MESSAGES,
                    Command = ERDM_Command.GET_COMMAND_RESPONSE,
                    PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK_OVERFLOW,
                    ParameterData = first.SelectMany(m => m.ToPayloadData()).ToArray()
                }
                : new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE) { Parameter = message.Parameter, Command = ERDM_Command.GET_COMMAND_RESPONSE };
            response.SourceUID = message.DestUID;
            response.DestUID = message.SourceUID;
            response.SubDevice = message.SubDevice;
            response.TransactionCounter = message.TransactionCounter;
            helper!.ReceiveMessage(response);
            return Task.CompletedTask;
        });
        using (helper)
        {
            var bag = new ParameterBag(ERDM_Parameter.QUEUED_MESSAGE);
            var process = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, SubDevice.Root, bag, DataTreeBranch.FromObject(ERDM_Status.ADVISORY, null, bag, ERDM_Command.GET_COMMAND));
            await process.Run(helper);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(process.State, Is.EqualTo(PeerToPeerProcess.EPeerToPeerProcessState.Failed));
                Assert.That(process.ParameterBag.PID, Is.EqualTo(ERDM_Parameter.QUEUED_MESSAGE), "the NACK is not one of STATUS_MESSAGES");
                Assert.That(process.ReceivedStatusMessages.ParsedObject as RDMStatusMessage[], Has.Length.EqualTo(25));
            }
        }
    }

    /// <summary>
    /// A queued message can be the acknowledge of a SET, without data: the value of the parameter is not known by it. The queued answer to a
    /// GET (or a SET with a value) is the value, also an empty text.
    /// </summary>
    [Test, MaxTime(20000)]
    [TestCase(ERDM_Command.SET_COMMAND_RESPONSE, null, null)]
    [TestCase(ERDM_Command.SET_COMMAND_RESPONSE, "New", "New")]
    [TestCase(ERDM_Command.GET_COMMAND_RESPONSE, "", "")]
    [TestCase(ERDM_Command.GET_COMMAND_RESPONSE, "New", "New")]
    public async Task TestQueuedAcknowledgeOfASetIsNoValue(ERDM_Command command, string? label, string? expected)
    {
        var uid = new UID(0x7B8C, 0x0007);
        AsyncRDMRequestHelper? helper = null;
        helper = new AsyncRDMRequestHelper(message =>
        {
            helper!.ReceiveMessage(new RDMMessage
            {
                Parameter = ERDM_Parameter.DEVICE_LABEL,
                Command = command,
                SourceUID = message.DestUID,
                DestUID = message.SourceUID,
                SubDevice = message.SubDevice,
                TransactionCounter = message.TransactionCounter,
                ParameterData = System.Text.Encoding.ASCII.GetBytes(label ?? string.Empty)
            });
            return Task.CompletedTask;
        });
        using (helper)
        {
            var bag = new ParameterBag(ERDM_Parameter.QUEUED_MESSAGE);
            var process = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, SubDevice.Root, bag, DataTreeBranch.FromObject(ERDM_Status.ADVISORY, null, bag, ERDM_Command.GET_COMMAND));
            await process.Run(helper);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(process.State, Is.EqualTo(PeerToPeerProcess.EPeerToPeerProcessState.Finished));
                Assert.That(process.ParameterBag.PID, Is.EqualTo(ERDM_Parameter.DEVICE_LABEL));
                Assert.That(process.ResponsePayloadObject.IsUnset, Is.EqualTo(expected is null));
                Assert.That(process.ResponsePayloadObject.ParsedObject, Is.EqualTo(expected));
            }
        }
    }

    /// <summary>The parts of an answer belong together: no other request to the device goes in between.</summary>
    [Test, MaxTime(20000)]
    public async Task TestNoOtherRequestBetweenTheParts()
    {
        var uid = new UID(0x7B8C, 0x0003);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        var module = generated.Modules.OfType<StatusMessagesModule>().Single();
        for (ushort subDevice = 1; subDevice <= 100; subDevice++)
            module.AddStatusMessage(new RDMStatusMessage(subDevice, ERDM_Status.ADVISORY, ERDM_StatusMessage.WATTS, 1));

        var order = new List<ERDM_Parameter>();
        AsyncRDMRequestHelper? helper = null;
        helper = new AsyncRDMRequestHelper(async message =>
        {
            lock (order)
                order.Add(message.Parameter);
            message.SourceUID = CONTROLLER;
            await Task.Delay(20);
            helper!.ReceiveMessage(generated.ProcessRequestMessage_Internal(message)!);
        });
        using (helper)
        {
            var bag = new ParameterBag(ERDM_Parameter.STATUS_MESSAGES);
            var messages = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, SubDevice.Root, bag, DataTreeBranch.FromObject(ERDM_Status.ADVISORY, null, bag, ERDM_Command.GET_COMMAND));
            var running = messages.Run(helper);
            await Wait.UntilAsync(() => { lock (order) return order.Count > 0; });
            var label = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, SubDevice.Root, new ParameterBag(ERDM_Parameter.DEVICE_LABEL));
            await Task.WhenAll(running, label.Run(helper));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(messages.ResponsePayloadObject.ParsedObject as RDMStatusMessage[], Has.Length.EqualTo(100));
                Assert.That(label.ResponsePayloadObject.ParsedObject, Is.EqualTo("Spec Test Device"));
                Assert.That(order.Last(), Is.EqualTo(ERDM_Parameter.DEVICE_LABEL), string.Join(", ", order));
            }
        }
    }

    /// <summary>A remote device disposed while it is still read asks nothing any more: it would take the messages away from its successor.</summary>
    [Test, MaxTime(30000)]
    public async Task TestDisposedWhileReadAsksNoMore([Values(1, 5, 8, 11, 14)] int disposeAtRequest)
    {
        var uid = new UID(0x7B8D, (uint)disposeAtRequest);
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        int requests = 0;
        MockDevice? remote = null;
        GlobalTestSetup.DropRequest = message =>
        {
            if (message.DestUID == uid && Interlocked.Increment(ref requests) >= disposeAtRequest)
                Volatile.Read(ref remote)?.Dispose(); // the first requests can be sent before the constructor returns
            return false;
        };
        remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.IsDisposed);
        Assert.That(remote.IsDisposed, Is.True, $"precondition: {requests} requests");
        await Task.Delay(2500); // what is under way ends (also the model, which is shared by all devices of it)
        int before = Volatile.Read(ref requests);
        await Task.Delay(500);
        Assert.That(Volatile.Read(ref requests) - before, Is.Zero, "requests of a disposed device");
    }

    /// <summary>
    /// A device is disposed while a request of the regular update waits for its answer, which never comes: when the wait is over, the
    /// update does not go on with the next parameters (this took the messages away from the next device object for the same UID).
    /// </summary>
    [Test, MaxTime(30000)]
    public async Task TestDisposedDuringTheUpdateAsksNoMore()
    {
        var uid = new UID(0x7B8C, 0x0006);
        using var timeouts = new ShortTimeouts();
        using var generated = new ModuleSpecTestDevice(uid, SubDevice.Root, new StatusMessagesModule());
        using var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.AllDataPulled);
        Assert.That(remote.AllDataPulled, Is.True, "precondition");

        ERDM_Parameter? unanswered = null;
        var after = new List<ERDM_Parameter>();
        GlobalTestSetup.DropRequest = message =>
        {
            if (message.DestUID != uid)
                return false;
            lock (after)
            {
                if (unanswered is null && message.Parameter is ERDM_Parameter.QUEUED_MESSAGE or ERDM_Parameter.STATUS_MESSAGES)
                    return false;
                if (unanswered is null)
                {
                    unanswered = message.Parameter;
                    remote.Dispose();
                    return true;
                }
                if (message.Parameter == unanswered)
                    return true; // the same request once more
                after.Add(message.Parameter);
                return false;
            }
        };
        await Wait.UntilAsync(() => { lock (after) return unanswered is not null; });
        Assert.That(remote.IsDisposed, Is.True, "precondition");
        await Task.Delay(GlobalTimers.Instance.RequestTimeout * 2 + 1000);
        lock (after)
            Assert.That(after, Is.Empty, $"requests of a disposed device after {unanswered}");
    }

    private static RDMMessage queued(ModuleSpecTestDevice device)
    {
        var response = device.ProcessRequestMessage_Internal(new RDMMessage
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = device.UID,
            SourceUID = CONTROLLER,
            Parameter = ERDM_Parameter.QUEUED_MESSAGE,
            SubDevice = SubDevice.Root,
            ParameterData = PayloadTestTools.GetRequestData(ERDM_Parameter.QUEUED_MESSAGE, ERDM_Status.ADVISORY)
        });
        Assert.That(response, Is.Not.Null);
        return response!;
    }
}
