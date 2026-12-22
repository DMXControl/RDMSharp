using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// Requirements of E1.37-1 for CURVE / OUTPUT_RESPONSE_TIME / MODULATION_FREQUENCY (4.6, 4.8, 4.10), LOCK_STATE / LOCK_PIN (3.7, 3.9),
/// PRESET_MERGEMODE and the level resolution of the dimmer (4.2).
/// </summary>
public class TestE1_37_1ModulesSpec
{
    private static readonly UID CONTROLLER_UID = new UID(0x7CBF, 0x0001);
    private static readonly RDMLockStateDescription[] LOCK_STATES = { new RDMLockStateDescription(1, "Panel"), new RDMLockStateDescription(2, "All") };

    private static UID uid(int offset) => new UID((ushort)(0x7C80 + offset), 0x00453700u + (uint)offset);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [TearDown]
    public void TearDown() => GlobalTestSetup.DropRequest = null;

    #region CURVE, OUTPUT_RESPONSE_TIME, MODULATION_FREQUENCY

    [Test]
    public void TestSettingsAreNumberedFromOneWithoutGaps()
    {
        Assert.Throws<ArgumentException>(() => new CurveModule(1, new RDMCurveDescription(1, "A"), new RDMCurveDescription(3, "C")), "a gap");
        Assert.Throws<ArgumentException>(() => new OutputResponseTimeModule(2, new RDMOutputResponseTimeDescription(2, "B"), new RDMOutputResponseTimeDescription(3, "C")), "not from 1");
        Assert.Throws<ArgumentException>(() => new ModulationFrequencyModule(1, new RDMModulationFrequencyDescription(1, 100, "A"), new RDMModulationFrequencyDescription(5, 500, "E")));

        // the order of the list does not matter
        var curves = new CurveModule(2, new RDMCurveDescription(3, "C"), new RDMCurveDescription(1, "A"), new RDMCurveDescription(2, "B"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(curves.Count, Is.EqualTo(3));
            Assert.That(curves._generatedCurves.Select(c => c.CurveId), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(curves.IdDescriptionPair, Is.EquivalentTo(new Dictionary<byte, string> { { 1, "A" }, { 2, "B" }, { 3, "C" } }));
        }
    }

    [Test]
    public void TestNoListOfSettings()
    {
        // null is no list: the initial setting can not exist
        Assert.Throws<ArgumentOutOfRangeException>(() => new CurveModule(1, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OutputResponseTimeModule(1, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ModulationFrequencyModule(1, null!));
    }

    [Test]
    public void TestGeneratedSettingByThePropertyHasToExist()
    {
        using var generated = new MockGeneratedDevice1(uid(0), new IModule[] { new CurveModule(1, new RDMCurveDescription(1, "A"), new RDMCurveDescription(2, "B")) });
        var module = generated.Modules.OfType<CurveModule>().Single();
        Assert.Throws<ArgumentOutOfRangeException>(() => module.CurrentId = 3);
        module.CurrentId = 2;
        Assert.That(module.CurrentId, Is.EqualTo(2));
        Assert.That(generated.GetAllParameterValues()[ERDM_Parameter.CURVE], Is.EqualTo(new RDMCurve(2, 2)));
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteFollowsTheNumberOfSettings()
    {
        var deviceUid = uid(1);
        using var generated = new MockGeneratedDevice1(deviceUid);
        using var remote = new ValueInjectDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        using var module = new CurveModule(remote);
        var changes = new ConcurrentQueue<string?>();
        module.PropertyChanged += (_, e) => changes.Enqueue(e.PropertyName);

        remote.Inject(ERDM_Parameter.CURVE, new RDMCurve(3, 3));
        await Wait.UntilAsync(() => module.CurrentId == 3);
        Assert.That(module.IdDescriptionPair.Keys, Is.EquivalentTo(new byte[] { 1, 2, 3 }));

        remote.Inject(ERDM_Parameter.CURVE, new RDMCurve(1, 2));
        await Wait.UntilAsync(() => module.Count == 2 && module.CurrentId == 1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.IdDescriptionPair.Keys, Is.EquivalentTo(new byte[] { 1, 2 }), "a setting the device no longer has can not be selected");
            Assert.That(changes, Does.Contain(nameof(CurveModule.CurrentId)));
            Assert.That(changes, Does.Contain(nameof(CurveModule.Count)));
            Assert.That(changes, Does.Contain(nameof(CurveModule.IdDescriptionPair)));
        }

        // a description that changes later replaces the one read before
        remote.Inject(ERDM_Parameter.CURVE_DESCRIPTION, new RDMCurveDescription(2, "Square"), (byte)2);
        await Wait.UntilAsync(() => module.IdDescriptionPair[2] == "Square");
        remote.Inject(ERDM_Parameter.CURVE_DESCRIPTION, new RDMCurveDescription(2, "Linear"), (byte)2);
        await Wait.UntilAsync(() => module.IdDescriptionPair[2] == "Linear");
        Assert.That(module.IdDescriptionPair[2], Is.EqualTo("Linear"));
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteUserSelectionSendsASetAndShowsItAfterTheAck()
    {
        var deviceUid = uid(2);
        var sets = recordSets(deviceUid, ERDM_Parameter.MODULATION_FREQUENCY);
        using var generated = new MockGeneratedDevice1(deviceUid, new IModule[] { new ModulationFrequencyModule(1,
            new RDMModulationFrequencyDescription(1, 1000, "1kHz"),
            new RDMModulationFrequencyDescription(2, 2000, "2kHz")) });
        var generatedModule = generated.Modules.OfType<ModulationFrequencyModule>().Single();
        using var remote = new MockDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.Modules.OfType<ModulationFrequencyModule>().Any());
        var module = remote.Modules.OfType<ModulationFrequencyModule>().Single();
        await Wait.UntilAsync(() => module.CurrentId == 1 && module.IdDescriptionPair.Count == 2);
        Assert.That(sets, Is.Empty, "reading the device sends no SET");

        module.CurrentId = 2;
        await Wait.UntilAsync(() => generatedModule.CurrentId == 2 && module.CurrentId == 2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sets.Select(s => s.Value), Is.EqualTo(new object[] { (byte)2 }), "one SET for one change of the user");
            Assert.That(module.CurrentId, Is.EqualTo(2));
            Assert.That(generatedModule.CurrentId, Is.EqualTo(2));
        }
    }

    #endregion

    #region LOCK_STATE, LOCK_PIN

    [Test]
    public void TestLockStateWriteProtectsOtherParameters()
    {
        using var generated = new MockGeneratedDevice1(uid(3), new IModule[] { new LockModule(0, 1234, LOCK_STATES) });
        var module = generated.Modules.OfType<LockModule>().Single();
        Assert.That(module, Is.InstanceOf<IWriteProtection>());
        Assert.That(module.IsWriteProtected(ERDM_Parameter.DMX_START_ADDRESS), Is.False, "unlocked");

        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(1234, 1))));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.IsWriteProtected(ERDM_Parameter.DMX_START_ADDRESS), Is.True);
            Assert.That(module.IsWriteProtected(ERDM_Parameter.IDENTIFY_DEVICE), Is.True);
            Assert.That(module.IsWriteProtected(ERDM_Parameter.LOCK_STATE), Is.False, "the lock state stays settable, the device can be unlocked");
            Assert.That(module.IsWriteProtected(ERDM_Parameter.LOCK_PIN), Is.False);
        }

        // the lock does not protect LOCK_PIN and LOCK_STATE themselves
        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_PIN, new SetLockPinRequest(4321, 1234))));
        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(4321, 0))));
        Assert.That(module.IsWriteProtected(ERDM_Parameter.DMX_START_ADDRESS), Is.False, "unlocked again");
    }

    [Test]
    public void TestModuleWithoutDeviceProtectsNothing()
    {
        var module = new LockModule(1, 1234, LOCK_STATES);
        Assert.That(module.IsWriteProtected(ERDM_Parameter.DMX_START_ADDRESS), Is.False, "the lock state is applied when the module gets its device");
    }

    [Test]
    public async Task TestGeneratedPinNeedsTheCurrentPin()
    {
        using var generated = new MockGeneratedDevice1(uid(4), new IModule[] { new LockModule(0, null, LOCK_STATES) });
        var module = generated.Modules.OfType<LockModule>().Single();
        Assert.That(module.LockPin, Is.Null, "no PIN set");

        Assert.That(await module.SetLockPin(1111, 2222), Is.False, "the current PIN is the default 0000");
        Assert.That(await module.SetLockPin(1111, LockModule.DEFAULT_LOCK_PIN), Is.True);
        Assert.That(await module.SetLockPin(2222, 0), Is.False);
        Assert.That(await module.SetLockPin(2222, 1111), Is.True);
        Assert.That(module.LockPin, Is.EqualTo(2222));
        await Assert.ThatAsync(() => module.SetLockPin(1, 10000), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.Throws<ArgumentOutOfRangeException>(() => new LockModule(0, 10000, LOCK_STATES));
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteChangesThePinWithTheCurrentPin()
    {
        var deviceUid = uid(5);
        var sets = recordSets(deviceUid, ERDM_Parameter.LOCK_PIN);
        using var generated = new MockGeneratedDevice1(deviceUid, new IModule[] { new LockModule(0, 1234, LOCK_STATES) });
        var generatedModule = generated.Modules.OfType<LockModule>().Single();
        using var remote = new MockDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.Modules.OfType<LockModule>().Any());
        var module = remote.Modules.OfType<LockModule>().Single();
        await Wait.UntilAsync(() => module.LockPin == 1234 && module.LockState == 0);
        Assert.That(module.IsWriteProtected(ERDM_Parameter.DMX_START_ADDRESS), Is.False, "a remote device decides this itself");

        Assert.That(await module.SetLockPin(4321, 1111), Is.False, "a wrong current PIN");
        Assert.That(module.LockPin, Is.EqualTo(1234));
        Assert.That(await module.SetLockPin(4321, 1234), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.LockPin, Is.EqualTo(4321));
            Assert.That(generatedModule.LockPin, Is.EqualTo(4321));
            Assert.That(sets.Select(s => s.Value), Is.EqualTo(new object[] { new SetLockPinRequest(4321, 1111), new SetLockPinRequest(4321, 1234) }));
        }

        // right after it learned the lock state, the module can change it; the known PIN goes with it
        Assert.That(await module.SetLockState(2), Is.True);
        Assert.That(await module.SetLockState(0), Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.LockState, Is.Zero);
            Assert.That(generatedModule.LockState, Is.Zero);
        }
    }

    #endregion

    #region PRESET_MERGEMODE

    [Test]
    public async Task TestGeneratedSetsItsMergeMode()
    {
        using var generated = new MockGeneratedDevice1(uid(6), new IModule[] { new PresetsModule_E1_37_1_2012(new RDMPresetInfo(maximumSceneNumber: 2), ERDM_MergeMode.DEFAULT, new GeneratedPreset(1), new GeneratedPreset(2)) });
        var module = generated.Modules.OfType<PresetsModule_E1_37_1_2012>().Single();
        Assert.That(module.CurrentMergeMode, Is.EqualTo(ERDM_MergeMode.DEFAULT));

        Assert.That(await module.SetCurrentMergeMode(ERDM_MergeMode.HTP), Is.True);
        Assert.That(module.CurrentMergeMode, Is.EqualTo(ERDM_MergeMode.HTP));
        Assert.That(generated.GetAllParameterValues()[ERDM_Parameter.PRESET_MERGEMODE], Is.EqualTo(ERDM_MergeMode.HTP));
        await Assert.ThatAsync(() => module.SetCurrentMergeMode((ERDM_MergeMode)0x10), Throws.TypeOf<ArgumentOutOfRangeException>());

        module.CurrentMergeMode = ERDM_MergeMode.LTP;
        Assert.That(module.CurrentMergeMode, Is.EqualTo(ERDM_MergeMode.LTP));
    }

    [Test, MaxTime(60000)]
    public async Task TestRemoteMergeModeWaitsForTheDevice()
    {
        var deviceUid = uid(7);
        var sets = recordSets(deviceUid, ERDM_Parameter.PRESET_MERGEMODE);
        using var generated = new MockGeneratedDevice1(deviceUid, new IModule[] { new PresetsModule_E1_37_1_2012(new RDMPresetInfo(maximumSceneNumber: 2), ERDM_MergeMode.DEFAULT, new GeneratedPreset(1), new GeneratedPreset(2)) });
        var generatedModule = generated.Modules.OfType<PresetsModule_E1_37_1_2012>().Single();
        using var remote = new MockDevice(deviceUid);
        await Wait.UntilAsync(() => remote.AllDataPulled, 30000);
        await Wait.UntilAsync(() => remote.Modules.OfType<PresetsModule_E1_37_1_2012>().Any());
        var module = remote.Modules.OfType<PresetsModule_E1_37_1_2012>().Single();
        await Wait.UntilAsync(() => module.CurrentMergeMode == ERDM_MergeMode.DEFAULT);

        Assert.That(await module.SetCurrentMergeMode(ERDM_MergeMode.HTP), Is.True);
        await Wait.UntilAsync(() => module.CurrentMergeMode == ERDM_MergeMode.HTP);
        Assert.That(generatedModule.CurrentMergeMode, Is.EqualTo(ERDM_MergeMode.HTP));

        module.CurrentMergeMode = ERDM_MergeMode.LTP;
        await Wait.UntilAsync(() => generatedModule.CurrentMergeMode == ERDM_MergeMode.LTP && module.CurrentMergeMode == ERDM_MergeMode.LTP);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.CurrentMergeMode, Is.EqualTo(ERDM_MergeMode.LTP));
            Assert.That(sets.Select(s => s.Value), Is.EqualTo(new object[] { ERDM_MergeMode.HTP, ERDM_MergeMode.LTP }));
        }
    }

    #endregion

    #region Dimmer level resolution

    /// <summary>E1.37-1 4.2: a device with fewer than 16 bits uses the most significant bits, truncates the lower bits of a SET and pads them with 0.</summary>
    [Test]
    public async Task TestLevelsUseTheMostSignificantBits()
    {
        var info = new RDMDimmerInfo(0x0000, 0x8000, 0x1000, 0xFFFF, 0, 8, false);
        using var generated = new MockGeneratedDevice1(uid(8), new IModule[] { new DimmerModule(info, new RDMMinimumLevel(0x0123, 0x0123, false)) });
        var module = generated.Modules.OfType<DimmerModule>().Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(module.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(0x0100, 0x0100, false)), "the initial level is truncated as well");
            Assert.That(module.MaximumLevel, Is.EqualTo(0xFF00));
        }

        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.MAXIMUM_LEVEL, (ushort)0x12FF)));
        assertGet(generated, ERDM_Parameter.MAXIMUM_LEVEL, (ushort)0x1200);
        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.MINIMUM_LEVEL, new RDMMinimumLevel(0x80FF, 0x80FF, true))));
        assertGet(generated, ERDM_Parameter.MINIMUM_LEVEL, new RDMMinimumLevel(0x8000, 0x8000, true));

        Assert.That(await module.SetMaximumLevel(0x2345), Is.True);
        Assert.That(module.MaximumLevel, Is.EqualTo(0x2300));
        Assert.That(await module.SetMinimumLevel(0x0010, 0x0010, false), Is.True);
        Assert.That(module.MinimumLevel, Is.EqualTo(new RDMMinimumLevel(0x0000, 0x0000, false)));
    }

    [Test]
    public void TestFullResolutionKeepsTheLevels()
    {
        var info = new RDMDimmerInfo(0x0000, 0x8000, 0x1000, 0xFFFF, 0, 16, false);
        using var generated = new MockGeneratedDevice1(uid(9), new IModule[] { new DimmerModule(info) });
        assertSetAck(generated.ProcessRequestMessage_Internal(set(generated.UID, ERDM_Parameter.MAXIMUM_LEVEL, (ushort)0x12FF)));
        assertGet(generated, ERDM_Parameter.MAXIMUM_LEVEL, (ushort)0x12FF);
    }

    #endregion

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
    private static RDMMessage set(UID deviceUid, ERDM_Parameter parameter, object value) => new RDMMessage()
    {
        Command = ERDM_Command.SET_COMMAND,
        DestUID = deviceUid,
        SourceUID = CONTROLLER_UID,
        Parameter = parameter,
        SubDevice = SubDevice.Root,
        ParameterData = PayloadTestTools.SetRequestData(parameter, value),
    };
    private static void assertGet(MockGeneratedDevice1 device, ERDM_Parameter parameter, object expected)
    {
        var response = device.ProcessRequestMessage_Internal(new RDMMessage()
        {
            Command = ERDM_Command.GET_COMMAND,
            DestUID = device.UID,
            SourceUID = CONTROLLER_UID,
            Parameter = parameter,
            SubDevice = SubDevice.Root,
        });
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
            Assert.That(response!.ResponseType, Is.EqualTo(ERDM_ResponseType.ACK), response.ToString());
            Assert.That(response.Command, Is.EqualTo(ERDM_Command.SET_COMMAND_RESPONSE));
        }
    }
}
