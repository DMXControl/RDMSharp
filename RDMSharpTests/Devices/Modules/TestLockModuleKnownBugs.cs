using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// Behaviour of LOCK_STATE and LOCK_PIN (E1.37-1 3.7, 3.9) the module once did not have.
/// </summary>
public class TestLockModuleKnownBugs
{
    private static readonly UID CONTROLLER_UID = new UID(0x7BFF, 0x0003);

    private static UID uid(int offset) => new UID((ushort)(0x7BF8 + offset), 0x004C4B10u + (uint)offset);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [TearDown]
    public void TearDown() => GlobalTestSetup.DropRequest = null;

    /// <summary>E1.37-1 3.9: the recommended default PIN code is 0x0000, a device without a PIN set can get one with LOCK_PIN.</summary>
    [Test]
    public void TestPinCanBeSetFromTheDefaultPin()
    {
        using var generated = new MockGeneratedDevice1(uid(0), new IModule[] { new LockModule(0, null, new RDMLockStateDescription(1, "Lock")) });
        var response = generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_PIN, new SetLockPinRequest(1234, 0)));
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), "the current PIN is the default 0000");
        Assert.That(generated.Modules.OfType<LockModule>().Single().LockPin, Is.EqualTo(1234));
    }

    /// <summary>
    /// E1.37-1 3.7: when the SET functionality of a PID is locked, a SET of it is NACKed with NR_WRITE_PROTECT.
    /// The device here has one lock state, it locks all settings.
    /// </summary>
    [Test]
    public void TestLockedDeviceRejectsSetsWithWriteProtect()
    {
        using var generated = new MockGeneratedDevice1(uid(1), new IModule[] { new LockModule(1, 1234, new RDMLockStateDescription(1, "All settings locked")) });
        Assert.That(generated.Modules.OfType<LockModule>().Single().LockState, Is.EqualTo(1));

        var response = generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.DMX_START_ADDRESS, (ushort)42));
        Assert.That(response, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.NACK_REASON));
            Assert.That(response.NackReason, Is.EqualTo(ERDM_NackReason.WRITE_PROTECT));
            Assert.That(generated.Modules.OfType<DMX_StartAddressModule>().Single().DMXAddress, Is.EqualTo(1), "the locked setting is not changed");
        }
    }

    /// <summary>A controller that reads a PIN the device reports must not write it back: a SET is a change requested by the user.</summary>
    [Test, MaxTime(60000)]
    public async Task TestReadingAChangedPinSendsNoSet()
    {
        var deviceUid = uid(2);
        var sets = new ConcurrentQueue<RDMMessage>();
        GlobalTestSetup.DropRequest = m =>
        {
            if (m.DestUID == deviceUid && m.Command == ERDM_Command.SET_COMMAND && m.Parameter == ERDM_Parameter.LOCK_PIN)
                sets.Enqueue(m);
            return false;
        };
        using var generated = new MockGeneratedDevice1(deviceUid);
        using var remote = new ValueInjectDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = new LockModule(remote);
        remote.Inject(ERDM_Parameter.LOCK_PIN, (ushort)1234);
        await Wait.UntilAsync(() => module.LockPin == 1234);

        remote.Inject(ERDM_Parameter.LOCK_PIN, (ushort)4321);
        await Wait.UntilAsync(() => !sets.IsEmpty, 1000);
        Assert.That(sets, Is.Empty, "reading a value is no reason to send a SET");
    }

    /// <summary>A device with no lock states besides unlocked: <c>null</c> as list is no list, as the constructor intends.</summary>
    [Test]
    public void TestNoListOfLockStates()
    {
        LockModule? module = null;
        Assert.DoesNotThrow(() => module = new LockModule(0, 1234, null!));
        Assert.That(module!.Count, Is.Zero);
    }

    private static RDMMessage set(UID deviceUid, ERDM_Parameter parameter, object value) => new RDMMessage()
    {
        Command = ERDM_Command.SET_COMMAND,
        DestUID = deviceUid,
        SourceUID = CONTROLLER_UID,
        Parameter = parameter,
        SubDevice = SubDevice.Root,
        ParameterData = PayloadTestTools.SetRequestData(parameter, value),
    };
}
