using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace RDMSharp.RDM.Device;

public class ParameterMetadata : INotifyPropertyChanged
{
    public readonly ERDM_Parameter Parameter;

    public event PropertyChangedEventHandler PropertyChanged;

    private EQueuedParameterCapabilitiesStatus _queuedCapabilitiesStatus = EQueuedParameterCapabilitiesStatus.Unknown;
    public EQueuedParameterCapabilitiesStatus QueuedCapabilitiesStatus
    {
        get
        {
            return _queuedCapabilitiesStatus;
        }
        internal set
        {
            if (_queuedCapabilitiesStatus == value)
                return;
            _queuedCapabilitiesStatus = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QueuedCapabilitiesStatus)));
        }
    }

    private DateTime _lastUpdated = DateTime.MinValue;
    public DateTime LastUpdated
    {
        get
        {
            return _lastUpdated;
        }
        private set
        {
            if (_lastUpdated == value)
                return;
            _lastUpdated = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastUpdated)));
        }
    }

    // the requests of a parameter run on several threads: the lists are changed and read under their lock, readers get a copy
    private readonly List<PeerToPeerProcess> peerToPeerProcesses = new List<PeerToPeerProcess>();
    public IReadOnlyCollection<PeerToPeerProcess> PeerToPeerProcesses
    {
        get { lock (peerToPeerProcesses) return peerToPeerProcesses.ToArray(); }
    }

    private readonly List<RequestResponseHistoryEntry> requestResponseHistory = new List<RequestResponseHistoryEntry>();
    public IReadOnlyCollection<RequestResponseHistoryEntry> RequestResponseHistory
    {
        get { lock (requestResponseHistory) return requestResponseHistory.ToArray(); }
    }

    public event EventHandler<RequestResponseHistoryEntry> OnRequestResponseHistoryAdded;

    /// <summary>How many requests (each with its answer) of a parameter are kept; the oldest go first.</summary>
    public static int MaxHistoryEntries { get; set; } = 200;

    public ParameterMetadata(ERDM_Parameter parameter)
    {
        Parameter = parameter;
    }

    #region How the requests ended
    private int answeredCount;
    private int timedOutCount;
    private int failedCount;
    private readonly ConcurrentDictionary<ERDM_NackReason, int> nackCounts = new();

    /// <summary>Requests answered with an ACK (the parameter works).</summary>
    public int AnsweredCount => answeredCount;
    /// <summary>Requests without any answer.</summary>
    public int TimedOutCount => timedOutCount;
    /// <summary>Requests answered with a NACK, by its reason (e.g. UNKNOWN_PID: the device does not know the parameter).</summary>
    public IReadOnlyDictionary<ERDM_NackReason, int> NackCounts => nackCounts;
    /// <summary>Requests that failed otherwise (e.g. an answer that could not be read).</summary>
    public int FailedCount => failedCount;
    /// <summary>How the last request ended.</summary>
    public EParameterRequestOutcome LastOutcome { get; private set; }
    /// <summary>The reason of the last NACK (with <see cref="LastOutcome"/> <see cref="EParameterRequestOutcome.Nack"/>).</summary>
    public ERDM_NackReason? LastNackReason { get; private set; }
    public DateTime? LastOutcomeTime { get; private set; }

    /// <summary>Counts how a request of the parameter ended (called when it is done).</summary>
    internal void RecordOutcome(PeerToPeerProcess process)
    {
        EParameterRequestOutcome outcome;
        if (process.NackReason is ERDM_NackReason reason)
        {
            nackCounts.AddOrUpdate(reason, 1, (_, n) => n + 1);
            LastNackReason = reason;
            outcome = EParameterRequestOutcome.Nack;
        }
        else if (process.TimedOut)
        {
            System.Threading.Interlocked.Increment(ref timedOutCount);
            outcome = EParameterRequestOutcome.TimedOut;
        }
        else if (process.State == PeerToPeerProcess.EPeerToPeerProcessState.Finished)
        {
            System.Threading.Interlocked.Increment(ref answeredCount);
            outcome = EParameterRequestOutcome.Answered;
        }
        else
        {
            System.Threading.Interlocked.Increment(ref failedCount);
            outcome = EParameterRequestOutcome.Failed;
        }
        LastOutcome = outcome;
        LastOutcomeTime = DateTime.Now;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastOutcome)));
    }
    #endregion

    private readonly ConcurrentDictionary<EParameterAnomaly, ParameterAnomaly> anomalies = new();
    /// <summary>What the device (a device model: its devices) does with this parameter that is not as the standard says.</summary>
    public IReadOnlyCollection<ParameterAnomaly> Anomalies => anomalies.Values.OrderBy(a => a.Kind).ToArray();
    public event EventHandler<ParameterAnomaly> AnomalyReported;

    internal ParameterAnomaly ReportAnomaly(EParameterAnomaly kind, UID uid, string detail)
    {
        var anomaly = anomalies.GetOrAdd(kind, k => new ParameterAnomaly(Parameter, k));
        anomaly.Add(uid, detail);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Anomalies)));
        AnomalyReported?.Invoke(this, anomaly);
        return anomaly;
    }

    internal void AddPeerToPeerProcess(PeerToPeerProcess process)
    {
        process.PropertyChanged += Process_PropertyChanged;
        process.OnRequestResponseHistoryAdded += Process_OnRequestResponseHistoryAdded;
        lock (peerToPeerProcesses)
            peerToPeerProcesses.Add(process);
    }

    private void Process_OnRequestResponseHistoryAdded(object sender, RequestResponseHistoryEntry entry)
    {
        int max = Math.Max(1, MaxHistoryEntries);
        lock (requestResponseHistory)
        {
            requestResponseHistory.Add(entry);
            if (requestResponseHistory.Count > max)
                requestResponseHistory.RemoveRange(0, requestResponseHistory.Count - max);
        }
        OnRequestResponseHistoryAdded?.Invoke(this, entry);
    }

    /// <summary>A process that is done: out of the list, and its events no longer keep it (and this) alive.</summary>
    private void removePeerToPeerProcess(PeerToPeerProcess process)
    {
        lock (peerToPeerProcesses)
            peerToPeerProcesses.Remove(process);
        process.PropertyChanged -= Process_PropertyChanged;
        process.OnRequestResponseHistoryAdded -= Process_OnRequestResponseHistoryAdded;
    }

    private void Process_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        PeerToPeerProcess process = sender as PeerToPeerProcess;
        switch (e.PropertyName)
        {
            case nameof(process.State):
                switch (process.State)
                {
                    case PeerToPeerProcess.EPeerToPeerProcessState.Finished:
                        removePeerToPeerProcess(process);
                        LastUpdated = DateTime.Now;
                        break;
                    case PeerToPeerProcess.EPeerToPeerProcessState.Failed:
                        removePeerToPeerProcess(process);
                        break;
                }
                break;

        }
    }
}
/// <summary>How a request of a parameter ended.</summary>
public enum EParameterRequestOutcome : byte
{
    /// <summary>Not asked for so far.</summary>
    None,
    /// <summary>An ACK.</summary>
    Answered,
    /// <summary>A NACK (see <see cref="ParameterMetadata.LastNackReason"/>).</summary>
    Nack,
    /// <summary>No answer at all.</summary>
    TimedOut,
    /// <summary>Failed otherwise (e.g. an answer that could not be read).</summary>
    Failed,
}

public enum EQueuedParameterCapabilitiesStatus : byte
{
    Unknown = 0b00000000,
    QueuedMessagesParameterSupported = 0b00000010,
    Try_1 = 0b00000100,
    Try_2 = 0b00001000,
    Try_3 = 0b00010000,
    Pending = 0b00100000,
    Supported = 0b01000000,
    NotSupported = 0b10000000,
}