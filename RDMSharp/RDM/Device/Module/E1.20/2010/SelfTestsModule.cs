using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The self tests of E1.20: SELF_TEST_DESCRIPTION names each one (1 to 254), PERFORM_SELFTEST starts one, all of them (255) or stops
/// them (0) and tells whether one runs. SELFTEST_ENHANCED (E1.20-2025) gives the status and the result code of each one.
/// <list type="bullet">
/// <item>A self test the device does not have is answered with DATA_OUT_OF_RANGE.</item>
/// <item>A generated device ends a self test after <see cref="TestDuration"/>, earlier with SELF_TEST_OFF.</item>
/// <item>A remote device is read again every second while a self test runs, the regular update comes only every minute.</item>
/// </list>
/// </summary>
public sealed class SelfTestsModule : AbstractParameterIDModule
{
    private const string _moduleName = "SelfTests";
    private const string _moduleDisplayName = "Self Tests";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.PERFORM_SELFTEST,
        ERDM_Parameter.SELF_TEST_DESCRIPTION,
        ERDM_Parameter.SELFTEST_ENHANCED
    };
    private static readonly ERDM_Parameter[] _basicParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.PERFORM_SELFTEST,
        ERDM_Parameter.SELF_TEST_DESCRIPTION
    };

    /// <summary>Stops all self tests.</summary>
    public const byte SelfTestOff = 0x00;
    /// <summary>Runs all self tests.</summary>
    public const byte SelfTestAll = 0xFF;

    /// <summary>How long a remote device is read again while a self test runs, at most.</summary>
    public static TimeSpan MaxFollowTime { get; set; } = TimeSpan.FromMinutes(30);
    /// <summary>How often a remote device is read while a self test runs.</summary>
    public static TimeSpan FollowInterval { get; set; } = TimeSpan.FromSeconds(1);

    public override string DisplayName => _moduleDisplayName;

    private readonly RDMSelfTestDescription[] _generatedTests;
    private readonly GetSelfTestEnhancedResponse _initialEnhanced;
    private readonly ConcurrentDictionary<object, object> descriptionDict = new ConcurrentDictionary<object, object>();
    private readonly object sync = new object();
    private CancellationTokenSource runningTest;
    private int following;

    /// <summary>How long a self test of a generated device runs.</summary>
    public TimeSpan TestDuration { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>The self tests and their descriptions known so far.</summary>
    public IReadOnlyDictionary<byte, string> Tests
    {
        get
        {
            var result = new SortedDictionary<byte, string>();
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.SELF_TEST_DESCRIPTION, out object value) == true
                && value is ConcurrentDictionary<object, object> dict)
                foreach (var description in dict.Values.OfType<RDMSelfTestDescription>())
                    if (description.SelfTestRequester is not SelfTestOff and not SelfTestAll)
                        result[description.SelfTestRequester] = description.Description ?? string.Empty;
            return result;
        }
    }

    /// <summary>A self test runs; <c>null</c> until known.</summary>
    public bool? IsActive
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.PERFORM_SELFTEST, out object value) == true && value is bool active)
                return active;
            return null;
        }
    }

    /// <summary>The self test a generated device runs (<see cref="SelfTestAll"/> for all), <c>null</c> without.</summary>
    public byte? RunningTest { get; private set; }

    /// <summary>The status of each self test (SELFTEST_ENHANCED), <c>null</c> if the device does not give it.</summary>
    public GetSelfTestEnhancedResponse Enhanced
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.SELFTEST_ENHANCED, out object value) == true)
                return value as GetSelfTestEnhancedResponse;
            return null;
        }
    }

    /// <summary>The device gives the status of each self test.</summary>
    public bool SupportsEnhanced => IsSupportedByDevice(ERDM_Parameter.SELFTEST_ENHANCED);

    /// <param name="tests">The self tests, numbered 1 to 254.</param>
    public SelfTestsModule(params RDMSelfTestDescription[] tests) : this(null, tests)
    {
    }
    /// <param name="enhanced">The status of each self test (SELFTEST_ENHANCED), <c>null</c> if the device does not give it.</param>
    /// <param name="tests">The self tests, numbered 1 to 254.</param>
    public SelfTestsModule(GetSelfTestEnhancedResponse enhanced, params RDMSelfTestDescription[] tests) : base(
        _moduleName,
        enhanced is null ? _basicParameters : _moduleParameters)
    {
        tests ??= Array.Empty<RDMSelfTestDescription>();
        if (tests.Length == 0)
            throw new ArgumentException("At least one self test", nameof(tests));
        foreach (var test in tests)
            if (test.SelfTestRequester is SelfTestOff or SelfTestAll)
                throw new ArgumentOutOfRangeException(nameof(tests), $"Self tests are numbered 1 to 254, not {test.SelfTestRequester}");
        if (tests.Select(t => t.SelfTestRequester).Distinct().Count() != tests.Length)
            throw new ArgumentException("Each self test number once", nameof(tests));
        _generatedTests = tests;
        _initialEnhanced = enhanced;
    }
    public SelfTestsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        foreach (var test in _generatedTests)
            descriptionDict[test.SelfTestRequester] = test;
        device.setParameterValue(ERDM_Parameter.SELF_TEST_DESCRIPTION, descriptionDict);
        device.setParameterValue(ERDM_Parameter.PERFORM_SELFTEST, false);
        if (_initialEnhanced is not null)
            device.setParameterValue(ERDM_Parameter.SELFTEST_ENHANCED, _initialEnhanced);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.SELF_TEST_DESCRIPTION:
                OnPropertyChanged(nameof(Tests));
                break;
            case ERDM_Parameter.PERFORM_SELFTEST:
                OnPropertyChanged(nameof(IsActive));
                if (newValue is true)
                    follow();
                break;
            case ERDM_Parameter.SELFTEST_ENHANCED:
                OnPropertyChanged(nameof(Enhanced));
                break;
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (parameter == ERDM_Parameter.PERFORM_SELFTEST && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.PERFORM_SELFTEST && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.Value is not IConvertible convertible)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            byte number = convertible.ToByte(null);
            if (number is not SelfTestOff and not SelfTestAll && !descriptionDict.ContainsKey(number))
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            if (number == SelfTestOff)
                stopGenerated();
            else
                startGenerated(number);
            return response(message);
        }
        return base.handleRequest(message);
    }

    private void startGenerated(byte number)
    {
        CancellationTokenSource cts = new CancellationTokenSource();
        lock (sync)
        {
            runningTest?.Cancel();
            runningTest = cts;
            RunningTest = number;
        }
        ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.PERFORM_SELFTEST, true);
        OnPropertyChanged(nameof(RunningTest));
        Task.Delay(TestDuration, cts.Token).ContinueWith(t =>
        {
            if (!t.IsCanceled)
                stopGenerated(cts);
        }, TaskScheduler.Default);
    }

    private void stopGenerated(CancellationTokenSource only = null)
    {
        lock (sync)
        {
            if (only is not null && runningTest != only)
                return;
            runningTest?.Cancel();
            runningTest = null;
            RunningTest = null;
        }
        ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.PERFORM_SELFTEST, false);
        OnPropertyChanged(nameof(RunningTest));
    }

    /// <summary>A generated device changes the status of its self tests (SELFTEST_ENHANCED).</summary>
    public bool SetEnhanced(GetSelfTestEnhancedResponse enhanced)
    {
        if (ParentGeneratedDevice is null || !SupportedParameters.Contains(ERDM_Parameter.SELFTEST_ENHANCED) || enhanced is null)
            return false;
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SELFTEST_ENHANCED, enhanced);
        return true;
    }

    /// <summary>Reads a remote device every <see cref="FollowInterval"/> until no self test runs any more.</summary>
    private void follow()
    {
        if (ParentRemoteDevice is null || Interlocked.Exchange(ref following, 1) == 1)
            return;
        RunSafe(async () =>
        {
            try
            {
                DateTime end = DateTime.UtcNow + MaxFollowTime;
                while (!IsDisposed && DateTime.UtcNow < end)
                {
                    await Task.Delay(FollowInterval);
                    await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.PERFORM_SELFTEST);
                    if (SupportsEnhanced)
                        await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.SELFTEST_ENHANCED);
                    if (IsActive != true)
                        break;
                }
            }
            finally
            {
                Interlocked.Exchange(ref following, 0);
            }
        });
    }

    /// <summary>Starts the self test <paramref name="number"/> (1 to 254).</summary>
    public Task<bool> Run(byte number)
    {
        if (number is SelfTestOff or SelfTestAll)
            throw new ArgumentOutOfRangeException(nameof(number), "Self tests are numbered 1 to 254");
        return perform(number);
    }
    /// <summary>Starts all self tests.</summary>
    public Task<bool> RunAll() => perform(SelfTestAll);
    /// <summary>Stops all self tests.</summary>
    public Task<bool> Stop() => perform(SelfTestOff);

    private async Task<bool> perform(byte number)
    {
        if (ParentGeneratedDevice is not null)
        {
            if (number is not SelfTestOff and not SelfTestAll && !descriptionDict.ContainsKey(number))
                return false;
            if (number == SelfTestOff)
                stopGenerated();
            else
                startGenerated(number);
            return true;
        }
        if (ParentRemoteDevice is null)
            return false;
        if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.PERFORM_SELFTEST, number))
            return false;
        // the state is not part of the answer to the SET
        await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.PERFORM_SELFTEST);
        if (SupportsEnhanced)
            await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.SELFTEST_ENHANCED);
        if (number != SelfTestOff)
            follow();
        return true;
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.DestUID = request.SourceUID;
        message.SourceUID = request.DestUID;
        message.Parameter = request.Parameter;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        return message;
    }

    protected override void OnDispose()
    {
        lock (sync)
        {
            runningTest?.Cancel();
            runningTest = null;
        }
        base.OnDispose();
    }
}
