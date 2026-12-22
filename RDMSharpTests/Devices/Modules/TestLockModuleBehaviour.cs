using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// LOCK_STATE (E1.37-1 3.7), LOCK_STATE_DESCRIPTION (3.8) and LOCK_PIN (3.9):
/// lock state 0x00 is unlocked, the lock states are numbered from 1, SET LOCK_STATE carries the PIN (ignored by a device without PIN),
/// a wrong PIN is NR_DATA_OUT_OF_RANGE, a PIN outside of 0000-9999 NR_FORMAT_ERROR.
/// </summary>
public class TestLockModuleBehaviour
{
    private static readonly UID CONTROLLER_UID = new UID(0x7BFF, 0x0002);
    private static readonly RDMLockStateDescription[] LOCK_STATES = { new RDMLockStateDescription(1, "Panel"), new RDMLockStateDescription(2, "All") };

    private static UID uid(int offset) => new UID((ushort)(0x7BD0 + offset), 0x004C4B00u + (uint)offset);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [TearDown]
    public void TearDown() => GlobalTestSetup.DropRequest = null;

    [Test]
    public void TestTheInitialLockStateHasToExist()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LockModule(3, 1234, LOCK_STATES));
        var unlockedOnly = new LockModule(0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(unlockedOnly.Count, Is.Zero, "0x00 (unlocked) is no lock state of its own");
            Assert.That(unlockedOnly.DisplayName, Is.EqualTo("Lock"));
        }
    }

    [Test]
    public void TestDuplicateLockStateThrowsAtTheCaller()
    {
        var ex = Assert.Catch(() => new MockGeneratedDevice1(uid(0), new IModule[] { new LockModule(0, 1234, new RDMLockStateDescription(1, "Panel"), new RDMLockStateDescription(1, "Panel again")) }));
        Assert.That(ex!.ToString(), Does.Contain("already used"));
    }

    [Test]
    public void TestModuleWithoutDeviceHasNoValues()
    {
        var module = new LockModule(0, 1234, LOCK_STATES);
        module.LockState = null;
        module.LockPin = null;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.LockState, Is.Null, "the values are applied when the module gets its device");
            Assert.That(module.LockPin, Is.Null);
            Assert.That(module.Count, Is.EqualTo(2));
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.LOCK_STATE, ERDM_Command.SET_COMMAND), Is.True);
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.LOCK_PIN, ERDM_Command.SET_COMMAND), Is.True);
            Assert.That(module.IsHandlingParameter(ERDM_Parameter.LOCK_STATE, ERDM_Command.GET_COMMAND), Is.False, "the device answers the GET from its values");
        }
    }

    [Test]
    public void TestGeneratedAnswersLockStateAndDescriptions()
    {
        using var generated = new MockGeneratedDevice1(uid(0), new IModule[] { new LockModule(0, 1234, LOCK_STATES) });
        assertAck(generated, get(generated.UID, ERDM_Parameter.LOCK_STATE), new GetLockStateResponse(0, 2));
        foreach (var lockState in LOCK_STATES)
            assertAck(generated, get(generated.UID, ERDM_Parameter.LOCK_STATE_DESCRIPTION, PayloadTestTools.GetRequestData(ERDM_Parameter.LOCK_STATE_DESCRIPTION, lockState.LockStateId)), lockState);

        // valid are 1 to the number of lock states
        assertNack(generated.ProcessRequestMessage_Internal(get(generated.UID, ERDM_Parameter.LOCK_STATE_DESCRIPTION, PayloadTestTools.GetRequestData(ERDM_Parameter.LOCK_STATE_DESCRIPTION, (byte)3))), ERDM_NackReason.DATA_OUT_OF_RANGE);
    }

    [Test]
    public void TestDeviceWithoutPinIgnoresThePinOfLockState()
    {
        using var generated = new MockGeneratedDevice1(uid(0), new IModule[] { new LockModule(0, null, LOCK_STATES) });
        var module = generated.Modules.OfType<LockModule>().Single();

        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(4321, 2))));
        Assert.That(module.LockState, Is.EqualTo(2));
        assertAck(generated, get(generated.UID, ERDM_Parameter.LOCK_STATE), new GetLockStateResponse(2, 2));

        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(0, 0))));
        Assert.That(module.LockState, Is.Zero, "0x00 unlocks");
    }

    [Test]
    public async Task TestGeneratedChangesItsOwnLock()
    {
        using var generated = new MockGeneratedDevice1(uid(0), new IModule[] { new LockModule(0, 1234, LOCK_STATES) });
        var module = generated.Modules.OfType<LockModule>().Single();
        await Wait.UntilAsync(() => module.LockState == 0 && module.LockPin == 1234);

        await Assert.ThatAsync(() => module.SetLockPin(10000), Throws.TypeOf<ArgumentOutOfRangeException>(), "a PIN is 0000-9999");
        await Assert.ThatAsync(() => module.SetLockState(3), Throws.TypeOf<ArgumentOutOfRangeException>(), "the device has 2 lock states");

        Assert.That(await module.SetLockState(2), Is.True);
        Assert.That(await module.SetLockPin(9999), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.LockState, Is.EqualTo(2));
            Assert.That(module.LockPin, Is.EqualTo(9999));
        }
        assertAck(generated, get(generated.UID, ERDM_Parameter.LOCK_STATE), new GetLockStateResponse(2, 2));
        assertAck(generated, get(generated.UID, ERDM_Parameter.LOCK_PIN), (ushort)9999);

        // the new PIN is needed to unlock
        assertNack(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(1234, 0))), ERDM_NackReason.DATA_OUT_OF_RANGE);
        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(9999, 0))));
        Assert.That(module.LockState, Is.Zero);
    }

    [Test]
    public void TestModuleChecksTheRequestItself()
    {
        // the device checks the length of the data before it asks the module, the module does it as well when it gets a request directly
        using var generated = new MockGeneratedDevice1(uid(0), new IModule[] { new LockModule(0, 1234, LOCK_STATES) });
        var module = generated.Modules.OfType<LockModule>().Single();

        // a PDL other than 3 (LOCK_STATE) or 4 (LOCK_PIN) can not be built by the parser, so the bytes are needed here
        assertNack(module.HandleRequest(set(generated.UID, ERDM_Parameter.LOCK_STATE, new byte[] { 0x04, 0xD2 })), ERDM_NackReason.FORMAT_ERROR);
        assertNack(module.HandleRequest(set(generated.UID, ERDM_Parameter.LOCK_PIN, new byte[] { 0x10, 0xE1, 0x04 })), ERDM_NackReason.FORMAT_ERROR);
        // a PIN outside of 0000-9999: the parser refuses to build it, the payload object does not check the range
        assertNack(module.HandleRequest(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(10000, 1).ToPayloadData())), ERDM_NackReason.FORMAT_ERROR);
        assertNack(module.HandleRequest(set(generated.UID, ERDM_Parameter.LOCK_PIN, new SetLockPinRequest(10000, 1234).ToPayloadData())), ERDM_NackReason.FORMAT_ERROR);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.LockState, Is.Zero, "a rejected request changes nothing");
            Assert.That(module.LockPin, Is.EqualTo(1234));
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteLocksTheDeviceWithItsPin()
    {
        var deviceUid = uid(1);
        var sets = recordSets(deviceUid, ERDM_Parameter.LOCK_STATE);
        using var generated = new MockGeneratedDevice1(deviceUid, new IModule[] { new LockModule(0, 1234, LOCK_STATES) });
        var generatedModule = generated.Modules.OfType<LockModule>().Single();
        using var remote = new MockDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.Modules.OfType<LockModule>().Any());
        var module = remote.Modules.OfType<LockModule>().Single();
        await Wait.UntilAsync(() => module.LockState == 0 && module.LockPin == 1234 && module.IdDescriptionPair.Count == 2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Count, Is.EqualTo(2));
            Assert.That(module.IdDescriptionPair, Is.EquivalentTo(LOCK_STATES.ToDictionary(l => l.LockStateId, l => l.Description)));
        }

        module.LockState = 2;
        await Wait.UntilAsync(() => generatedModule.LockState == 2 && module.LockState == 2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(generatedModule.LockState, Is.EqualTo(2));
            Assert.That(module.LockState, Is.EqualTo(2));
            Assert.That(sets.Select(s => s.Value), Has.Some.EqualTo(new SetLockStateRequest(1234, 2)), "SET LOCK_STATE carries the PIN of the device");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteWithoutDescriptionsStillKnowsTheLockStates()
    {
        var deviceUid = uid(2);
        using var generated = new MockGeneratedDevice1(deviceUid);
        using var remote = new ValueInjectDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        remote.Inject(ERDM_Parameter.LOCK_STATE, new GetLockStateResponse(0, 2));

        using var module = new LockModule(remote);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.Count, Is.EqualTo(2));
            Assert.That(module.IdDescriptionPair.Keys, Is.EquivalentTo(new byte[] { 1, 2 }), "every lock state can be selected, also without a description");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteReportsWhenTheDeviceRejectsTheLockState()
    {
        var deviceUid = uid(3);
        var sets = recordSets(deviceUid, ERDM_Parameter.LOCK_STATE);
        // the device does not know the parameter at all: it answers the SET with a NACK
        using var generated = new MockGeneratedDevice1(deviceUid);
        using var remote = new ValueInjectDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = new LockModule(remote);
        remote.Inject(ERDM_Parameter.LOCK_PIN, (ushort)1234);
        remote.Inject(ERDM_Parameter.LOCK_STATE, new GetLockStateResponse(0, 2));
        await Wait.UntilAsync(() => module.LockState == 0);
        Assert.That(module.LockPin, Is.EqualTo(1234));

        await Assert.ThatAsync(() => module.SetLockState(3), Throws.TypeOf<ArgumentOutOfRangeException>(), "the device has 2 lock states");
        Assert.That(await module.SetLockState(1), Is.False, "the device rejected the lock state");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sets.Select(s => s.Value), Has.Some.EqualTo(new SetLockStateRequest(1234, 1)));
            Assert.That(module.LockState, Is.Zero);
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteKeepsTheLockStateWhenTheDeviceRejectsIt()
    {
        var deviceUid = uid(4);
        var sets = recordSets(deviceUid, ERDM_Parameter.LOCK_STATE);
        using var generated = new MockGeneratedDevice1(deviceUid);
        using var remote = new ValueInjectDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = new LockModule(remote);
        remote.Inject(ERDM_Parameter.LOCK_STATE, new GetLockStateResponse(0, 2));
        await Wait.UntilAsync(() => module.LockState == 0);

        module.LockState = 1;
        await Wait.UntilAsync(() => !sets.IsEmpty);
        await Wait.UntilAsync(() => module.LockState == 0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sets.Select(s => ((SetLockStateRequest)s.Value).LockStateId), Has.Some.EqualTo((byte)1));
            Assert.That(module.LockState, Is.Zero, "the device rejected it: the module shows what the device has");
        }
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteKeepsThePinWhenTheDeviceRejectsIt()
    {
        var deviceUid = uid(5);
        var sets = recordSets(deviceUid, ERDM_Parameter.LOCK_PIN);
        using var generated = new MockGeneratedDevice1(deviceUid);
        using var remote = new ValueInjectDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = new LockModule(remote);
        remote.Inject(ERDM_Parameter.LOCK_PIN, (ushort)1234);
        await Wait.UntilAsync(() => module.LockPin == 1234);

        module.LockPin = 4321;
        await Wait.UntilAsync(() => !sets.IsEmpty);
        await Wait.UntilAsync(() => module.LockPin == 1234);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sets.Select(s => s.Value), Has.Some.EqualTo(new SetLockPinRequest(4321, 1234)), "SET LOCK_PIN: new PIN, then the current PIN");
            Assert.That(module.LockPin, Is.EqualTo(1234), "the device rejected it: the module shows what the device has");
        }
    }

    private static ConcurrentQueue<RDMMessage> recordSets(UID deviceUid, ERDM_Parameter parameter)
    {
        var sets = new ConcurrentQueue<RDMMessage>();
        GlobalTestSetup.DropRequest = m =>
        {
            if (m.DestUID == deviceUid && m.Command == ERDM_Command.SET_COMMAND && m.Parameter == parameter)
                sets.Enqueue(m);
            return false;
        };
        return sets;
    }

    private static RDMMessage get(UID deviceUid, ERDM_Parameter parameter, byte[]? data = null) => new RDMMessage()
    {
        Command = ERDM_Command.GET_COMMAND,
        DestUID = deviceUid,
        SourceUID = CONTROLLER_UID,
        Parameter = parameter,
        SubDevice = SubDevice.Root,
        ParameterData = data ?? Array.Empty<byte>(),
    };
    private static RDMMessage set(UID deviceUid, ERDM_Parameter parameter, object value) => set(deviceUid, parameter, PayloadTestTools.SetRequestData(parameter, value));
    private static RDMMessage set(UID deviceUid, ERDM_Parameter parameter, byte[] data) => new RDMMessage()
    {
        Command = ERDM_Command.SET_COMMAND,
        DestUID = deviceUid,
        SourceUID = CONTROLLER_UID,
        Parameter = parameter,
        SubDevice = SubDevice.Root,
        ParameterData = data,
    };
    private static void assertAck(MockGeneratedDevice1 device, RDMMessage request, object expected)
    {
        var response = device.ProcessRequestMessage_Internal(request);
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Value, Is.EqualTo(expected));
        }
    }
    private static void assertSetAck(RDMMessage? response)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK));
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
            Assert.That(response.PDL, Is.Zero);
        }
    }
    private static void assertNack(RDMMessage? response, ERDM_NackReason reason)
    {
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(reason));
        }
    }
}
