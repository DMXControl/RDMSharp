using RDMSharp.PayloadObject;
using System;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class RealTimeClockModule : AbstractParameterIDModule
{
    private const string _moduleName = "RealTimeClock";
    private const string _moduleDisplayName = "Real Time Clock";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.REAL_TIME_CLOCK;

    public override string DisplayName => _moduleDisplayName;

    /// <summary>
    /// How far the clock of a generated device is from the clock of this computer: a SET keeps the time it got and the clock runs on from
    /// there. The time is worked out when it is asked for, so the device does not have to store (and queue) a new value every second.
    /// </summary>
    private TimeSpan offset = TimeSpan.Zero;

    /// <summary>The present time of the clock of a generated device.</summary>
    private DateTime generatedNow => DateTime.Now + offset;

    /// <summary>The time of the clock, <c>null</c> as long as it is not known and for a clock that is not set.</summary>
    public DateTime? RealTimeClock
    {
        get
        {
            if (ParentGeneratedDevice is not null)
                return generatedNow;
            if (ParentDevice?.TryGetParameterValue(ERDM_Parameter.REAL_TIME_CLOCK, out object res) == true)
            {
                if (res is DateTime dateTime)
                    return dateTime;
                if (res is RDMRealTimeClock rdmRealTimeClock)
                    return rdmRealTimeClock.IsSet ? rdmRealTimeClock.Date : null;
            }
            return null;
        }
        set
        {
            if (value is not DateTime dateTime)
                return;
            if (ParentGeneratedDevice is not null)
                setGenerated(dateTime);

            if (ParentRemoteDevice is not null)
                RunSafe(() => SetClock(dateTime));
        }
    }
    /// <summary>The remote device answered, but its clock is not set (<see cref="RDMRealTimeClock.IsSet"/>).</summary>
    public bool IsClockUnset => ParentGeneratedDevice is null
        && ParentDevice?.TryGetParameterValue(ERDM_Parameter.REAL_TIME_CLOCK, out object res) == true && res is RDMRealTimeClock { IsSet: false };
    /// <summary>
    /// Sets the clock of every remote device that has one to the time of this computer if it is off by more than
    /// <see cref="SyncTolerance"/>: once it is read and then every <see cref="GlobalTimers.RealTimeClockUpdateTimerInterval"/>
    /// (<see cref="SyncClockIfNeeded"/>). Switched off, the clocks of the devices are only read.
    /// </summary>
    public static bool SyncRemoteClocks { get; set; } = true;

    /// <summary>How far the clock of a remote device may be off before it is set automatically (the clock has whole seconds only).</summary>
    public static TimeSpan SyncTolerance { get; set; } = TimeSpan.FromSeconds(2);

    public RealTimeClockModule() : base(
        _moduleName,
        _moduleParameter)
    {
    }
    public RealTimeClockModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter)
    {
        GlobalTimers.Instance.RealTimeClockUpdateTimerElapsed += Instance_RealTimeClockUpdateTimerElapsed;
        Task.Run(async () =>
        {
            await Task.Delay(500);
            if (SyncRemoteClocks)
                await SyncClockIfNeeded();
        });
    }
    protected override void OnDispose()
    {
        GlobalTimers.Instance.RealTimeClockUpdateTimerElapsed -= Instance_RealTimeClockUpdateTimerElapsed;
    }

    private void Instance_RealTimeClockUpdateTimerElapsed(object sender, EventArgs e)
    {
        if (SyncRemoteClocks)
            RunSafe(() => SyncClockIfNeeded());
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        // the value the device keeps is the time of the last SET (or of the start); a GET is answered with the running clock
        device.setParameterValue(ERDM_Parameter.REAL_TIME_CLOCK, new RDMRealTimeClock(generatedNow));
    }

    private void setGenerated(DateTime dateTime)
    {
        offset = dateTime - DateTime.Now;
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.REAL_TIME_CLOCK, new RDMRealTimeClock(dateTime));
        OnPropertyChanged(nameof(RealTimeClock));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.REAL_TIME_CLOCK)
            return command == ERDM_Command.GET_COMMAND || command == ERDM_Command.SET_COMMAND;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter != ERDM_Parameter.REAL_TIME_CLOCK)
            return base.handleRequest(message);

        RDMMessage answer;
        if (message.Command == ERDM_Command.GET_COMMAND)
            answer = new RDMMessage { ParameterData = new RDMRealTimeClock(generatedNow).ToPayloadData() };
        else
        {
            RDMRealTimeClock clock = null;
            try
            {
                clock = message.Value as RDMRealTimeClock;
            }
            catch (Exception)
            {
                // not parsed
            }
            // a date that does not exist (e.g. 31 February) or is before 2003 is not taken
            if (clock is not { IsSet: true })
                answer = new RDMMessage(message.PDL == RDMRealTimeClock.PDL ? ERDM_NackReason.DATA_OUT_OF_RANGE : ERDM_NackReason.FORMAT_ERROR);
            else
            {
                setGenerated(clock.Date);
                answer = new RDMMessage();
            }
        }
        answer.SourceUID = message.DestUID;
        answer.DestUID = message.SourceUID;
        answer.SubDevice = message.SubDevice;
        answer.Command = message.Command | ERDM_Command.RESPONSE;
        answer.Parameter = message.Parameter;
        return answer;
    }
    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.REAL_TIME_CLOCK:
                OnPropertyChanged(nameof(RealTimeClock));
                break;
        }
    }

    /// <summary>
    /// Reads the clock of the remote device again and sets it to the time of this computer only if it is off by more than
    /// <see cref="SyncTolerance"/> or has no value. Returns whether it was set.
    /// </summary>
    public async Task<bool> SyncClockIfNeeded()
    {
        if (ParentRemoteDevice is null)
            return false;
        await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.REAL_TIME_CLOCK);
        if (!NeedsSync(RealTimeClock, DateTime.Now))
            return false;
        return await SetClock(DateTime.Now);
    }

    /// <summary>Whether a clock that reads <paramref name="clock"/> at <paramref name="now"/> has to be set.</summary>
    public static bool NeedsSync(DateTime? clock, DateTime now)
        => clock is not DateTime value || (value - now).Duration() > SyncTolerance;

    public async Task<bool> SetClock(DateTime dateTime)
    {
        if (ParentGeneratedDevice is not null)
        {
            setGenerated(dateTime);
            return true;
        }
        if (ParentRemoteDevice is null)
            return false;
        return await ParentRemoteDevice.SetParameter(ERDM_Parameter.REAL_TIME_CLOCK, new RDMRealTimeClock(dateTime));
    }
}