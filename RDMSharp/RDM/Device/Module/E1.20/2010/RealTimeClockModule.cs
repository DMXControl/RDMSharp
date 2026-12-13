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

    public DateTime? RealTimeClock
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.REAL_TIME_CLOCK, out object res) == true)
            {
                if (res is DateTime dateTime)
                    return dateTime;
                if (res is RDMRealTimeClock rdmRealTimeClock)
                    return rdmRealTimeClock.Date;
            }
            return null;
        }
        set
        {
            if (ParentGeneratedDevice is not null)
                ParentGeneratedDevice.setParameterValue(ERDM_Parameter.REAL_TIME_CLOCK, new RDMRealTimeClock(value.Value));

            if (ParentRemoteDevice is not null)
                _ = SetClock(value.Value);
        }
    }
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
        GlobalTimers.Instance.PresentUpdateTimerElapsed -= Instance_PresentUpdateTimerElapsed;
    }

    private void Instance_RealTimeClockUpdateTimerElapsed(object sender, EventArgs e)
    {
        if (SyncRemoteClocks)
            RunSafe(() => SyncClockIfNeeded());
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        this.RealTimeClock = DateTime.Now;
        GlobalTimers.Instance.PresentUpdateTimerElapsed += Instance_PresentUpdateTimerElapsed;
    }

    private void Instance_PresentUpdateTimerElapsed(object sender, EventArgs e)
    {
        this.RealTimeClock = DateTime.Now;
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
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.REAL_TIME_CLOCK, new RDMRealTimeClock(dateTime));
            return true;
        }
        if (ParentRemoteDevice is null)
            return false;
        return await ParentRemoteDevice.SetParameter(ERDM_Parameter.REAL_TIME_CLOCK, new RDMRealTimeClock(dateTime));
    }
}