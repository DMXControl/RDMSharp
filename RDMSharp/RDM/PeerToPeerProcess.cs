using Microsoft.Extensions.Logging;
using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static RDMSharp.Metadata.JSON.Command;

namespace RDMSharp;

public class PeerToPeerProcess : INotifyPropertyChanged
{
    private static readonly ILogger Logger = Logging.CreateLogger<PeerToPeerProcess>();

    /// <summary>
    /// The maximum number of ACK_TIMER responses within one process (to the request and to the following QUEUED_MESSAGE requests),
    /// after that the process fails.
    /// </summary>
    internal const int MAX_ACK_TIMER_RESPONSES = 20;

    /// <summary>
    /// How long a process waits for the request of another process to the same device: one second longer than a request may take
    /// (<see cref="GlobalTimers.RequestTimeout"/>).
    /// </summary>
    internal static TimeSpan TransactionLockTimeout => TimeSpan.FromMilliseconds(GlobalTimers.Instance.RequestTimeout + 1000);

    public enum EPeerToPeerProcessState
    {
        Waiting,
        Running,
        Finished,
        Failed
    }
    public readonly ERDM_Command Command;
    public readonly UID UID;
    public readonly SubDevice SubDevice;
    public ParameterBag ParameterBag { get; private set; }
    public readonly DataTreeBranch RequestPayloadObject;
    private DataTreeBranch _responsePayloadObject = DataTreeBranch.Unset;
    public DataTreeBranch ResponsePayloadObject
    {
        get
        {
            return _responsePayloadObject;
        }
        private set
        {
            if (_responsePayloadObject == value)
                return;
            _responsePayloadObject = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ResponsePayloadObject)));
        }
    }

    public MetadataJSONObjectDefine Define { get; private set; }
    private EPeerToPeerProcessState _state = EPeerToPeerProcessState.Waiting;
    public EPeerToPeerProcessState State
    {
        get
        {
            return _state;
        }
        private set
        {
            if (_state == value)
                return;
            _state = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(State)));
        }
    }

    private Exception _exception;
    public Exception Exception
    {
        get
        {
            return _exception;

        }
        private set
        {
            if (_exception == value)
                return;
            _exception = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Exception)));
        }
    }

    /// <summary>
    /// The request got no answer at all (after the retries), this is no NACK.
    /// A device that does not answer can be a device that ignores a parameter it does not support, or a device that is too busy to answer.
    /// </summary>
    public bool TimedOut { get; private set; }
    /// <summary>The Parameter Data of the answer did not fit the define and was completed: what was completed; otherwise <c>null</c>.</summary>
    public string ResponseRepairNote { get; private set; }
    /// <summary>The Parameter Data of the answer did not fit the define and was ignored: why; otherwise <c>null</c>.</summary>
    public string ResponseIgnoredReason { get; private set; }

    /// <summary>
    /// The index of the request (the value of its first field, e.g. the id of a sensor), null if the request has no Parameter Data.
    /// </summary>
    internal object RequestIndex => RequestPayloadObject.Children is { Length: > 0 } children ? children[0].Value : null;

    private ERDM_NackReason? _nackReason;
    public ERDM_NackReason? NackReason
    {
        get
        {
            return _nackReason;
        }
        private set
        {
            if (_nackReason == value)
                return;
            _nackReason = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NackReason)));
        }
    }

    private RDMMessage request = null;
    private RDMMessage response = null;
    /// <summary>
    /// The flags of the controller in the request (E1.20-2025): with <see cref="ERDM_ControllerFlags.Unicode"/> the strings restricted to
    /// ASCII are written and read as UTF-8.
    /// </summary>
    public ERDM_ControllerFlags ControllerFlags { get; set; }
    public Func<RDMMessage, Task> BeforeSendMessage;
    public Func<RDMMessage, Task> ResponseMessage;

    // in the order of the requests (a bag has none: its last is not the last request when the process went on on another thread)
    private readonly ConcurrentQueue<RequestResponseHistoryEntry> requestResponseHistory = new ConcurrentQueue<RequestResponseHistoryEntry>();
    public IEnumerable<RequestResponseHistoryEntry> RequestResponseHistory => requestResponseHistory.ToList();

    internal event EventHandler<RequestResponseHistoryEntry> OnRequestResponseHistoryAdded;

    public byte MessageCounter => response?.MessageCounter ?? 0;
    private readonly SemaphoreSlim SemaphoreSlim = new SemaphoreSlim(1);

    public event PropertyChangedEventHandler PropertyChanged;

    public PeerToPeerProcess(ERDM_Command command, UID uid, SubDevice subDevice, ParameterBag parameterBag, DataTreeBranch? payloadObject = null)
    {
        if (command != ERDM_Command.GET_COMMAND)
            if (command != ERDM_Command.SET_COMMAND)
                throw new ArgumentException($"{nameof(command)} should be {ERDM_Command.GET_COMMAND} or {ERDM_Command.SET_COMMAND}");

        Command = command;
        UID = uid;
        SubDevice = subDevice;
        ParameterBag = parameterBag;
        RequestPayloadObject = payloadObject ?? DataTreeBranch.Unset;

        Logger?.LogTrace($"Create PeerToPeerProcess: {Command} UID: {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} PayloadObject: {RequestPayloadObject}");

        //if (ParameterBag.PID != ERDM_Parameter.QUEUED_MESSAGE)
        Define = MetadataFactory.GetDefine(ParameterBag);
    }

    /// <summary>
    /// The status messages of an answer in several parts that was not finished (a NACK or no answer for a later part), otherwise unset.
    /// The device tells each message once: those that came are not asked for again, they would be lost with the failed request.
    /// </summary>
    public DataTreeBranch ReceivedStatusMessages { get; private set; } = DataTreeBranch.Unset;

    private void keepStatusMessages(byte[] data)
    {
        try
        {
            var define = MetadataFactory.GetDefine(new ParameterBag(ERDM_Parameter.STATUS_MESSAGES, ParameterBag.ManufacturerID, ParameterBag.DeviceModelID, ParameterBag.SoftwareVersionID));
            if (define is not null && MetadataFactory.ValidatePayload(define, ECommandDublicate.GetResponse, data, out _) == EPayloadValidation.Valid)
                ReceivedStatusMessages = MetadataFactory.ParseDataToPayload(define, ECommandDublicate.GetResponse, data);
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
    }

    public async Task Run(AsyncRDMRequestHelper asyncRDMRequestHelper = null)
    {
        asyncRDMRequestHelper ??= RDMSharp.Instance.AsyncRDMRequestHelper;
        if (State != EPeerToPeerProcessState.Waiting)
            return;
        if (SemaphoreSlim.CurrentCount == 0)
            return;
        await SemaphoreSlim.WaitAsync();
        State = EPeerToPeerProcessState.Running;
        bool locked = false;
        List<byte> bytes = null;
        ERDM_Parameter? partsOf = null;
        // strings of the request and of the response in UTF-8 if the controller says so (the device understands it, see AbstractRDMCache)
        using var unicodeScope = Metadata.JSON.OneOfTypes.StringType.UnicodeScope(ControllerFlags.HasFlag(ERDM_ControllerFlags.Unicode));
        try
        {
            ECommandDublicate commandRequest = ECommandDublicate.GetRequest;
            if (Command == ERDM_Command.SET_COMMAND)
                commandRequest = ECommandDublicate.SetRequest;

            ECommandDublicate commandResponse = ECommandDublicate.GetResponse;
            if (Command == ERDM_Command.SET_COMMAND)
                commandResponse = ECommandDublicate.SetResponse;

            byte[] parameterData = null;
            if (Define != null)
                parameterData = MetadataFactory.ParsePayloadToData(Define, commandRequest, RequestPayloadObject).FirstOrDefault();
            request = new RDMMessage()
            {
                Command = Command,
                DestUID = UID,
                SubDevice = SubDevice,
                Parameter = ParameterBag.PID,
                ParameterData = parameterData,
                ControllerFlags_or_MessageCounter = (byte)ControllerFlags
            };
            bytes = new List<byte>();
            bool done = false;
            int counter = 0;
            int ackTimerCounter = 0;
            do
            {
                // One request at a time to a device. The lock is released whatever happens in between (an exception of a handler, a return),
                // and only if it is held: a wait that timed out goes on without the lock, it has nothing to release.
                // The wait outlasts one request that runs into its timeout, else the next one is sent while the device still answers.
                // It is kept until the last part of an answer in several parts (ACK_OVERFLOW): another request in between ends the answer.
                if (!locked)
                    locked = await RDMSharp.Instance.lockTransaktion(UID, TransactionLockTimeout);
                bool moreParts = false;
                RequestResponseHistoryEntry historyEntry;
                RequestResult responseResult;
                try
                {
                    counter++;
                    if (response?.ResponseType == ERDM_ResponseType.ACK)
                        return;
                    if (BeforeSendMessage != null)
                        await BeforeSendMessage(request);
                    historyEntry = new RequestResponseHistoryEntry(request);
                    requestResponseHistory.Enqueue(historyEntry);
                    RDMSharp.Instance?.addRequestResponseHistoryEntry(historyEntry);
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RequestResponseHistory)));
                    OnRequestResponseHistoryAdded?.Invoke(this, historyEntry);

                    responseResult = await asyncRDMRequestHelper.RequestMessage(request);
                    moreParts = responseResult.Success && responseResult.Response?.ResponseType == ERDM_ResponseType.ACK_OVERFLOW;
                }
                finally
                {
                    if (locked && !moreParts)
                    {
                        locked = false;
                        RDMSharp.Instance.unlockTransaktion(UID);
                    }
                }

                if (responseResult.Timeout)
                {
                    historyEntry.SetResponse(responseResult.Response, "Timeout");
                    TimedOut = true;
                    State = EPeerToPeerProcessState.Failed;
                    return;
                }
                if (responseResult.Disposing)
                {
                    historyEntry.SetResponse(responseResult.Response, "Disposing");
                    State = EPeerToPeerProcessState.Failed;
                    return;
                }
                if (!responseResult.Success ||
                    (responseResult.Response is not null && responseResult.Response.ResponseType == ERDM_ResponseType.NACK_REASON))
                {
                    historyEntry.SetResponse(responseResult.Response, "NACK");
                    State = EPeerToPeerProcessState.Failed;
                    NackReason = responseResult.Response?.NackReason;
                    if (responseResult.Response is not null)
                        ResponseMessage?.InvokeFailSafe(responseResult.Response);
                    return;
                }

                response = responseResult.Response;
                historyEntry.SetResponse(response);
                switch (responseResult.Response.ResponseType)
                {
                    case ERDM_ResponseType.ACK_TIMER:
                    case ERDM_ResponseType.ACK_TIMER_HI_RES:
                        if (response.AcknowledgeTimer is IAcknowledgeTimer timer)
                        {
                            // a device that answers every QUEUED_MESSAGE with ACK_TIMER again would keep this process running forever
                            // (seen live: a node answering for UID 0000:00000000, more than 1000 requests in 3 minutes)
                            if (++ackTimerCounter > MAX_ACK_TIMER_RESPONSES)
                            {
                                Logger?.LogWarning($"PeerToPeerProcess: {Command} UID: {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} failed: {MAX_ACK_TIMER_RESPONSES} ACK_TIMER responses");
                                State = EPeerToPeerProcessState.Failed;
                                return;
                            }
                            await Task.Delay(timer.EstimidatedResponseTime);
                            request = new RDMMessage()
                            {
                                Command = ERDM_Command.GET_COMMAND,
                                DestUID = UID,
                                SubDevice = SubDevice,
                                Parameter = ERDM_Parameter.QUEUED_MESSAGE,
                                ParameterData = new byte[] { 2 },
                                ControllerFlags_or_MessageCounter = (byte)ControllerFlags
                            };
                            //Send Message on next loop
                            continue;
                        }
                        break;
                    case ERDM_ResponseType.ACK:
                        bytes.AddRange(response.ParameterData);
                        done = true;
                        var _byteArray = bytes.ToArray();
                        bytes.Clear();
                        bytes = null;
                        if (request.Parameter == ERDM_Parameter.QUEUED_MESSAGE)
                        {
                            ParameterBag = new ParameterBag(response.Parameter, ParameterBag.ManufacturerID, ParameterBag.DeviceModelID, ParameterBag.SoftwareVersionID);
                            Define = MetadataFactory.GetDefine(ParameterBag);
                        }
                        global::RDMSharp.Metadata.JSON.Command? definedResponse = null;
                        Define?.GetCommand(commandResponse, out definedResponse);
                        if (Command == ERDM_Command.GET_COMMAND && response.Command == ERDM_Command.SET_COMMAND_RESPONSE && _byteArray.Length == 0)
                        {
                            // a queued message that only acknowledges a SET: it carries no value, not an empty one (a text would be emptied)
                            Logger?.LogDebug($"Response of {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} ({Command}) is the acknowledge of a SET, without a value");
                        }
                        else if (Define != null && definedResponse is null)
                        {
                            // the define has no such response (e.g. a device answers a GET of a parameter its define only knows a SET of):
                            // nothing to interpret it with, the Response stays Unset
                            Logger?.LogDebug($"Response of {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} ({Command}) is not interpreted: the define has no {commandResponse}");
                        }
                        else if (Define != null)
                        {
                            // the (put together) Parameter Data has to fit the define, otherwise it is not interpreted and the Response stays Unset
                            if (MetadataFactory.ValidatePayload(Define, commandResponse, _byteArray, out string reason) == EPayloadValidation.Valid)
                                ResponsePayloadObject = MetadataFactory.ParseDataToPayload(Define, commandResponse, _byteArray);
                            else if (MetadataFactory.IsNotApplicable(ParameterBag, commandResponse, _byteArray))
                                // no value, and no fault of the device: the Response stays Unset
                                Logger?.LogDebug($"Response of {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} ({Command}): not applicable at present");
                            else if (request.Parameter == ParameterBag.PID
                                && MetadataFactory.TryRepairPayload(Define, commandResponse, parameterData, _byteArray, out byte[] repaired, out string note)
                                && MetadataFactory.ValidatePayload(Define, commandResponse, repaired, out _) == EPayloadValidation.Valid)
                            {
                                Logger?.LogDebug($"Response of {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} ({Command}) is faulty ({reason}): {note}");
                                ResponseRepairNote = $"{reason}: {note}";
                                ResponsePayloadObject = MetadataFactory.ParseDataToPayload(Define, commandResponse, repaired);
                            }
                            else
                            {
                                Logger?.LogWarning($"Response of {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID} ({Command}) is ignored: {reason}");
                                ResponseIgnoredReason = reason;
                            }
                        }
                        State = EPeerToPeerProcessState.Finished;

                        ResponseMessage?.InvokeFailSafe(responseResult.Response);
                        return;
                    case ERDM_ResponseType.ACK_OVERFLOW:
                        bytes.AddRange(response.ParameterData);
                        partsOf = response.Parameter;
                        continue;

                }
                //if ((response.ResponseType == ERDM_ResponseType.ACK_TIMER ||
                //    response.ResponseType == ERDM_ResponseType.ACK_TIMER_HI_RES) && response.Value is IAcknowledgeTimer timer)
                //{
                //    await Task.Delay(timer.EstimidatedResponseTime);
                //    request.Parameter = ERDM_Parameter.QUEUED_MESSAGE;
                //    //Send Message on next loop
                //    continue;
                //}
                //if (response.ResponseType == ERDM_ResponseType.ACK)
                //{
                //    bytes.AddRange(response.ParameterData);
                //    done = true;
                //    var _byteArray = bytes.ToArray();
                //    bytes.Clear();
                //    bytes = null;
                //    if (request.Parameter == ERDM_Parameter.QUEUED_MESSAGE)
                //    {
                //        ParameterBag = new ParameterBag(response.Parameter, ParameterBag.ManufacturerID, ParameterBag.DeviceModelID, ParameterBag.SoftwareVersionID);
                //        Define = MetadataFactory.GetDefine(ParameterBag);
                //    }
                //    if (Define != null)
                //        ResponsePayloadObject = MetadataFactory.ParseDataToPayload(Define, commandResponse, _byteArray);
                //    State = EPeerToPeerProcessState.Finished;

                //    ResponseMessage?.InvokeFailSafe(responseResult.Response);
                //    return;
                //}
                //if (response.ResponseType == ERDM_ResponseType.ACK_OVERFLOW)
                //{
                //    bytes.AddRange(response.ParameterData);
                //    //Do nothing else send another Request
                //    //Send Message on next loop
                //    continue;
                //}
            }
            while (!done && State == EPeerToPeerProcessState.Running);
        }
        catch (TimeoutException te)
        {
            Logger?.LogInformation(te, $"Timeout while running PeerToPeerProcess: {Command} UID: {UID} SubDevice: {SubDevice} Parameter: {ParameterBag.PID}");
            State = EPeerToPeerProcessState.Failed;
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
            this.Exception = e;
            State = EPeerToPeerProcessState.Failed;
        }
        finally
        {
            if (locked)
                RDMSharp.Instance.unlockTransaktion(UID);
            if (State == EPeerToPeerProcessState.Failed && partsOf == ERDM_Parameter.STATUS_MESSAGES && bytes is { Count: > 0 })
                keepStatusMessages(bytes.ToArray());
            var last = requestResponseHistory.LastOrDefault();
            if (last is not null)
                if (last.State is null)
                    last.SetResponse(null, "Fail");
            SemaphoreSlim.Release();
        }
    }
}
