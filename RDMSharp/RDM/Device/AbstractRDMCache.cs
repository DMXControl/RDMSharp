using Microsoft.Extensions.Logging;
using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using static RDMSharp.PeerToPeerProcess;

namespace RDMSharp;

public abstract class AbstractRDMCache : IDisposable
{
    protected static ILogger Logger = Logging.CreateLogger<AbstractRDMCache>();
    protected bool IsDisposed { get; private set; }
    protected bool IsDisposing { get; private set; }
    internal ConcurrentDictionary<ParameterDataCacheBag, DataTreeBranch> parameterValuesDataTreeBranch { get; private set; } = new ConcurrentDictionary<ParameterDataCacheBag, DataTreeBranch>();
    protected ConcurrentDictionary<DataTreeObjectDependeciePropertyBag, object> parameterValuesDependeciePropertyBag { get; private set; } = new ConcurrentDictionary<DataTreeObjectDependeciePropertyBag, object>();

    protected ConcurrentDictionary<ERDM_Parameter, object> parameterValues { get; private set; } = new ConcurrentDictionary<ERDM_Parameter, object>();
    public virtual IReadOnlyDictionary<ERDM_Parameter, object> ParameterValues
    {
        get { return this.parameterValues?.AsReadOnly(); }
    }
    internal protected event EventHandler<ParameterValueAddedEventArgs> ParameterValueAdded;
    internal protected event EventHandler<ParameterValueChangedEventArgs> ParameterValueChanged;
    protected event EventHandler<ParameterRequestedEventArgs> ParameterRequested;
    protected ConcurrentDictionary<ERDM_Parameter, ParameterMetadata> parameterMetadataBag { get; private set; } = new ConcurrentDictionary<ERDM_Parameter, ParameterMetadata>();
    public virtual IReadOnlyDictionary<ERDM_Parameter, ParameterMetadata> ParameterMetadataBag
    {
        get { return this.parameterMetadataBag?.AsReadOnly(); }
    }
    internal protected event EventHandler<ParameterMetadata> ParameterMetadataAdded;

    public class ParameterValueAddedEventArgs : EventArgs
    {
        public readonly ERDM_Parameter Parameter;
        public readonly object Index;
        public readonly object Value;

        public ParameterValueAddedEventArgs(ERDM_Parameter parameter, object value, object index = null)
        {
            Parameter = parameter;
            Index = index;
            Value = value;
        }
    }
    public class ParameterValueChangedEventArgs : EventArgs
    {
        public readonly ERDM_Parameter Parameter;
        public readonly object Index;
        public readonly object NewValue;
        public readonly object OldValue;

        public ParameterValueChangedEventArgs(ERDM_Parameter parameter, object newValue, object oldValue, object index = null)
        {
            Parameter = parameter;
            Index = index;
            NewValue = newValue;
            OldValue = oldValue;
        }
    }
    public class ParameterRequestedEventArgs : EventArgs
    {
        public readonly ERDM_Parameter Parameter;
        public readonly object Index;

        public ParameterRequestedEventArgs(ERDM_Parameter parameter, object index = null)
        {
            Parameter = parameter;
            Index = index;
        }
    }

    public AbstractRDMCache()
    {

    }

    protected void InvokeParameterValueAdded(ParameterValueAddedEventArgs e)
    {
        this.ParameterValueAdded?.InvokeFailSafe(this, e);
    }

    protected void InvokeParameterValueChanged(ParameterValueChangedEventArgs e)
    {
        this.ParameterValueChanged?.InvokeFailSafe(this, e);
    }

    protected void updateParameterValuesDependeciePropertyBag(ERDM_Parameter parameter, DataTreeBranch dataTreeBranch)
    {
        object obj = dataTreeBranch.ParsedObject;
        if (obj == null)
            return;

        // a list of items (e.g. LIST_INTERFACES): a property of the item names the parameters read per item, the list itself is the value
        if (obj is Array array)
        {
            foreach (var p in array.GetType().GetElementType().GetProperties())
                foreach (var item in p.GetCustomAttributes<DataTreeObjectDependeciePropertyAttribute>())
                    parameterValuesDependeciePropertyBag.AddOrUpdate(item.Bag, array, (o1, o2) => array);
            return;
        }

        foreach (var p in obj.GetType().GetProperties().Where(p => p.GetCustomAttributes<DataTreeObjectDependeciePropertyAttribute>().Any()).ToList())
        {
            object value = p.GetValue(obj);
            foreach (var item in p.GetCustomAttributes<DataTreeObjectDependeciePropertyAttribute>())
                parameterValuesDependeciePropertyBag.AddOrUpdate(item.Bag, value, (o1, o2) => value);
        }
    }

    /// <summary>
    /// Whether the device declares support for <paramref name="parameter"/>. The base implementation knows no supported parameters.
    /// </summary>
    protected virtual bool IsParameterSupported(ERDM_Parameter parameter)
    {
        return true;
    }

    /// <summary>
    /// A QUEUED_MESSAGE request with nothing queued is answered with an empty STATUS_MESSAGES response,
    /// even if the device does not support STATUS_MESSAGES (E1.20 10.3.1). Such a response is only a
    /// "nothing queued" signal and must not create a STATUS_MESSAGES value for a device without STATUS_MESSAGES.
    /// </summary>
    private bool isQueuedStatusMessagesOfUnsupportedParameter(ParameterBag requestBag, PeerToPeerProcess ptpProcess)
    {
        return requestBag.PID == ERDM_Parameter.QUEUED_MESSAGE
            && ptpProcess.ParameterBag.PID == ERDM_Parameter.STATUS_MESSAGES
            && !IsParameterSupported(ERDM_Parameter.STATUS_MESSAGES);
    }

    protected void updateParameterValuesDataTreeBranch(ParameterDataCacheBag bag, DataTreeBranch dataTreeBranch)
    {
        parameterValuesDataTreeBranch.AddOrUpdate(bag, dataTreeBranch, (o1, o2) => dataTreeBranch);

        object valueToStore = dataTreeBranch.ParsedObject ?? dataTreeBranch;
        // store first, raise one event afterwards: the factories of AddOrUpdate can run more than once when threads race,
        // and a value that is polled again without a change is no change
        object old = null;
        bool added = false;
        object stored;
        if (bag.Index == null)
        {
            stored = this.parameterValues.AddOrUpdate(bag.Parameter,
                _ =>
                {
                    added = true;
                    old = null;
                    return valueToStore;
                },
                (_, o2) =>
                {
                    added = false;
                    old = o2;
                    if (o2 is IRDMPayloadObjectOneOf oneOf && o2.GetType() != valueToStore.GetType())
                        return (IRDMPayloadObjectOneOf)Activator.CreateInstance(oneOf.GetType(), valueToStore, oneOf.Count);
                    return valueToStore;
                });
        }
        else
        {
            stored = valueToStore;
            // the dictionary of the parameter, then the entry of the index: the update factory only reports what was stored before
            var dict = (ConcurrentDictionary<object, object>)this.parameterValues.AddOrUpdate(bag.Parameter,
                _ => new ConcurrentDictionary<object, object>(),
                (_, cd) => cd as ConcurrentDictionary<object, object> ?? new ConcurrentDictionary<object, object>());
            dict.AddOrUpdate(bag.Index,
                _ =>
                {
                    added = true;
                    old = null;
                    return valueToStore;
                },
                (_, o2) =>
                {
                    added = false;
                    old = o2;
                    return valueToStore;
                });
        }

        if (added)
            ParameterValueAdded?.InvokeFailSafe(this, new ParameterValueAddedEventArgs(bag.Parameter, stored, bag.Index));
        else if (!ValuesEqual(old, stored))
            ParameterValueChanged?.InvokeFailSafe(this, new ParameterValueChangedEventArgs(bag.Parameter, stored, old, bag.Index));

        ParameterRequested?.InvokeFailSafe(this, new ParameterRequestedEventArgs(bag.Parameter, bag.Index));
    }
    /// <summary>
    /// Compares parameter values by value: payload objects by their Parameter Data, arrays and lists element by element.
    /// A GET answered again with the same data creates a new object, that is no change.
    /// </summary>
    internal static bool ValuesEqual(object a, object b)
    {
        if (ReferenceEquals(a, b))
            return true;
        if (a is null || b is null)
            return false;
        if (a.GetType() != b.GetType())
            return false;
        if (a is not string && a is not IRDMPayloadObject && a is not DataTreeBranch
            && a is System.Collections.IEnumerable enumerableA && b is System.Collections.IEnumerable enumerableB)
        {
            var enumeratorA = enumerableA.GetEnumerator();
            var enumeratorB = enumerableB.GetEnumerator();
            while (true)
            {
                bool hasA = enumeratorA.MoveNext();
                bool hasB = enumeratorB.MoveNext();
                if (hasA != hasB)
                    return false;
                if (!hasA)
                    return true;
                if (!ValuesEqual(enumeratorA.Current, enumeratorB.Current))
                    return false;
            }
        }
        return a.Equals(b);
    }
    protected virtual async Task OnSendRDMMessage(RDMMessage rdmMessage)
    {
        await Task.CompletedTask;
    }
    protected virtual async Task OnResponseMessage(RDMMessage rdmMessage)
    {
        await Task.CompletedTask;
    }

    internal protected void tryAddParameterMetadata(ERDM_Parameter pid)
    {
        if (!parameterMetadataBag.ContainsKey(pid))
            if (parameterMetadataBag.TryAdd(pid, new ParameterMetadata(pid)))
                ParameterMetadataAdded?.InvokeFailSafe(this, parameterMetadataBag[pid]);
    }
    /// <summary>
    /// The flags of the controller set in a request (E1.20-2025, in the field of the message count): only those the device says it
    /// understands (CONTROLLER_FLAG_SUPPORT), none for a device that does not tell.
    /// </summary>
    protected virtual ERDM_ControllerFlags controllerFlags() => ERDM_ControllerFlags.None;

    internal async Task runPeerToPeerProcess(PeerToPeerProcess ptpProcess)
    {
        ptpProcess.ControllerFlags = controllerFlags();
        ptpProcess.BeforeSendMessage = OnSendRDMMessage;
        ptpProcess.ResponseMessage = OnResponseMessage;
        tryAddParameterMetadata(ptpProcess.ParameterBag.PID);

        var metadata = parameterMetadataBag[ptpProcess.ParameterBag.PID];
        metadata.AddPeerToPeerProcess(ptpProcess);
        await ptpProcess?.Run();
        try
        {
            metadata.RecordOutcome(ptpProcess);
            detectAnomalies(ptpProcess);
            if (ptpProcess.TimedOut)
                await OnProcessTimedOut(ptpProcess);
            else if (ptpProcess.State == EPeerToPeerProcessState.Finished || ptpProcess.NackReason.HasValue)
                OnProcessAnswered(ptpProcess);
            if (!ptpProcess.ReceivedStatusMessages.IsUnset && IsParameterSupported(ERDM_Parameter.STATUS_MESSAGES))
                updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ERDM_Parameter.STATUS_MESSAGES), ptpProcess.ReceivedStatusMessages);
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
    }

    /// <summary>
    /// Documents what is not as the standard says (see <see cref="EParameterAnomaly"/>): in the <see cref="ParameterMetadata"/> of the parameter;
    /// a device also tells its model, which collects it for all its devices.
    /// </summary>
    protected internal virtual void reportAnomaly(ERDM_Parameter parameter, EParameterAnomaly kind, UID uid, string detail)
    {
        try
        {
            tryAddParameterMetadata(parameter);
            parameterMetadataBag[parameter].ReportAnomaly(kind, uid, detail);
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
    }

    private void detectAnomalies(PeerToPeerProcess process)
    {
        var pid = process.ParameterBag.PID;
        if (process.ResponseRepairNote is not null)
            reportAnomaly(pid, EParameterAnomaly.FaultyPayloadRepaired, process.UID, process.ResponseRepairNote);
        if (process.ResponseIgnoredReason is not null)
            reportAnomaly(pid, EParameterAnomaly.FaultyPayloadIgnored, process.UID, process.ResponseIgnoredReason);
        // QUEUED_MESSAGE and STATUS_MESSAGES may be unknown to a device (they are optional); a probe of a PID nobody listed is not asked here
        if (process.NackReason == ERDM_NackReason.UNKNOWN_PID && pid != ERDM_Parameter.QUEUED_MESSAGE && pid != ERDM_Parameter.STATUS_MESSAGES && isListedOrRequired(pid))
            reportAnomaly(pid, EParameterAnomaly.UnknownPid, process.UID, $"{process.Command}: NACK UNKNOWN_PID");
    }

    /// <summary>The device lists the parameter or the standard requires it: an UNKNOWN_PID for it is an anomaly.</summary>
    protected internal virtual bool isListedOrRequired(ERDM_Parameter parameter) => false;

    /// <summary>
    /// A request got no answer at all. It says nothing about the parameter yet: the device can ignore a parameter it does not support
    /// (faulty implementation), or it is too busy or not reachable.
    /// </summary>
    protected virtual Task OnProcessTimedOut(PeerToPeerProcess process)
    {
        return Task.CompletedTask;
    }
    /// <summary>
    /// The device answered a request (an ACK or a NACK).
    /// </summary>
    protected virtual void OnProcessAnswered(PeerToPeerProcess process)
    {
    }
    /// <summary>
    /// Asks for DEVICE_INFO, every device has to answer it. Tells a device that ignores one parameter from a device that
    /// does not answer at all (not reachable, or too busy).
    /// </summary>
    protected async Task<bool> probeAlive(UID uid, SubDevice subDevice)
    {
        var probe = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, subDevice, new ParameterBag(ERDM_Parameter.DEVICE_INFO));
        probe.BeforeSendMessage = OnSendRDMMessage;
        probe.ResponseMessage = OnResponseMessage;
        await probe.Run();
        return probe.State == EPeerToPeerProcessState.Finished || probe.NackReason.HasValue;
    }
    protected async Task<bool> requestSetParameterWithEmptyPayload(ParameterBag parameterBag, MetadataJSONObjectDefine define, UID uid, SubDevice subDevice)
    {
        PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.SET_COMMAND, uid, subDevice, parameterBag);
        await runPeerToPeerProcess(ptpProcess);
        if (!ptpProcess.ResponsePayloadObject.IsUnset)
        {
            updateParameterValuesDependeciePropertyBag(parameterBag.PID, ptpProcess.ResponsePayloadObject);
            updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(parameterBag.PID), ptpProcess.ResponsePayloadObject);
            return ptpProcess.State == PeerToPeerProcess.EPeerToPeerProcessState.Finished;
        }
        return false;
    }
    protected async Task<bool> requestSetParameterWithPayload(ParameterBag parameterBag, MetadataJSONObjectDefine define, UID uid, SubDevice subDevice, object value)
    {
        define.GetCommand(Metadata.JSON.Command.ECommandDublicate.SetRequest, out var cmd);
        var req = cmd.Value.GetRequiredProperties();
        //if (req.Length == 1)
        //{
        DataTreeBranch dataTreeBranch = DataTreeBranch.FromObject(value, null, parameterBag, ERDM_Command.SET_COMMAND);
        PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.SET_COMMAND, uid, subDevice, parameterBag, dataTreeBranch);
        await runPeerToPeerProcess(ptpProcess);
        if (ptpProcess.State == PeerToPeerProcess.EPeerToPeerProcessState.Failed)
            throw new Exception($"Failed to set parameter {parameterBag.PID} with value {value}");
        if (ptpProcess.State == PeerToPeerProcess.EPeerToPeerProcessState.Finished)
        {
            if (ptpProcess.ResponsePayloadObject.IsEmpty && define.GetResponse.HasValue)
            {
                if (!(define.GetResponse.Equals(define.SetRequest) || define.SetRequest.Value.EnumValue == Metadata.JSON.Command.ECommandDublicate.GetResponse))
                {
                    if (define.GetResponse.Value.ListOfFields.Length == 1)
                    {
                        var first = dataTreeBranch.Children.FirstOrDefault(c => string.Equals(c.Name, define.GetResponse.Value.ListOfFields[0].ObjectType.Name));
                        dataTreeBranch = DataTreeBranch.FromObject(first.Value, null, parameterBag, ERDM_Command.GET_COMMAND_RESPONSE);

                        updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ptpProcess.ParameterBag.PID), dataTreeBranch);
                    }
                    else if (define.GetRequest.HasValue && define.GetRequest.Value.GetIsEmpty())
                    {
                        // the cached value can not be built from the SET (e.g. DMX_PERSONALITY: SET the personality, GET personality and count):
                        // read it again, else the cache keeps the old value although the device changed
                        await requestGetParameterWithEmptyPayload(parameterBag, define, uid, subDevice);
                    }
                    return true;
                }
                // an indexed parameter (the SET carries the index the GET asks for, e.g. DNS_IPV4_NAME_SERVER): the SET is the entry
                // of that index, not the whole list
                object index = indexOfSet(parameterBag.PID, define, dataTreeBranch);
                updateParameterValuesDataTreeBranch(index is null ? new ParameterDataCacheBag(ptpProcess.ParameterBag.PID) : new ParameterDataCacheBag(ptpProcess.ParameterBag.PID, index), dataTreeBranch);
                if (this.ParameterValues.TryGetValue(parameterBag.PID, out object cacheValue))
                {
                    if (index is not null && cacheValue is ConcurrentDictionary<object, object> indexed)
                        indexed.TryGetValue(index, out cacheValue);
                    if (!ValuesEqual(value, cacheValue))
                        throw new Exception($"Failed to set parameter {parameterBag.PID} with value {value}, cache value is {cacheValue}");
                }
            }
            else if (!ptpProcess.ResponsePayloadObject.IsUnset && define.GetResponse.HasValue)
                updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ptpProcess.ParameterBag.PID), ptpProcess.ResponsePayloadObject);
            return true;
        }
        //}
        return false;
    }

    /// <summary>
    /// The index a SET of an indexed parameter is for: the value of the field the GET request asks with (one field, also part of the
    /// SET). <c>null</c> for a parameter the cache does not hold by index.
    /// </summary>
    private object indexOfSet(ERDM_Parameter parameter, MetadataJSONObjectDefine define, DataTreeBranch set)
    {
        if (!this.parameterValues.TryGetValue(parameter, out object current) || current is not ConcurrentDictionary<object, object>)
            return null;
        if (!define.GetRequest.HasValue || define.GetRequest.Value.ListOfFields.Length != 1 || set.Children is null)
            return null;
        string name = define.GetRequest.Value.ListOfFields[0].ObjectType.Name;
        foreach (var child in set.Children)
            if (string.Equals(child.Name, name))
                return child.Value;
        return null;
    }

    /// <summary>
    /// The index a queued answer of an indexed parameter is for: the value of the field the GET request asks with (one field, also
    /// part of the answer, e.g. the sensor of SENSOR_VALUE). <c>null</c> for a parameter the cache holds without index.
    /// </summary>
    private object indexOfQueuedResponse(ParameterBag responseBag, DataTreeBranch response)
    {
        if (response.Children is null || responseBag.PID == ERDM_Parameter.QUEUED_MESSAGE || responseBag.PID == ERDM_Parameter.STATUS_MESSAGES)
            return null;
        if (this.parameterValues.TryGetValue(responseBag.PID, out object current) && current is not ConcurrentDictionary<object, object>)
            return null;
        MetadataJSONObjectDefine define;
        try
        {
            define = MetadataFactory.GetDefine(responseBag);
        }
        catch (Exception)
        {
            return null;
        }
        if (define is null || !define.GetRequest.HasValue || define.GetRequest.Value.ListOfFields is not { Length: 1 } fields)
            return null;
        string name = fields[0].ObjectType.Name;
        foreach (var child in response.Children)
            if (string.Equals(child.Name, name))
                return child.Value;
        return null;
    }

    /// <summary>
    /// The number of indexes of the range of <paramref name="intType"/> (in its own type, the loop counts with it): a range from 0
    /// (e.g. DNS_IPV4_NAME_SERVER 0 to 2) has one more than its maximum. The maximum, if the count does not fit into the type.
    /// </summary>
    private static IComparable indexCount(Metadata.JSON.OneOfTypes.IIntegerType intType)
    {
        object max = intType.GetMaximum();
        try
        {
            decimal count = Convert.ToDecimal(max) - Convert.ToDecimal(intType.GetMinimum()) + 1;
            return (IComparable)Convert.ChangeType(count, max.GetType());
        }
        catch (Exception e) when (e is OverflowException or InvalidCastException)
        {
            return (IComparable)max;
        }
    }

    protected async Task<byte> requestGetParameterWithEmptyPayload(ParameterBag parameterBag, MetadataJSONObjectDefine define, UID uid, SubDevice subDevice)
    {
        try
        {
            PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, subDevice, parameterBag);
            await runPeerToPeerProcess(ptpProcess);
            if (!ptpProcess.ResponsePayloadObject.IsUnset)
            {
                updateParameterValuesDependeciePropertyBag(ptpProcess.ParameterBag.PID, ptpProcess.ResponsePayloadObject);
                updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ptpProcess.ParameterBag.PID), ptpProcess.ResponsePayloadObject);
            }
            return ptpProcess.MessageCounter;
        }
        catch (Exception e)
        {
            Logger?.LogError(e, $"Failed to get parameter {parameterBag.PID} with empty payload");
        }
        return 0;
    }
    /// <summary>
    /// A GET of these is an action with an argument, no value to read for every index:
    /// <list type="bullet">
    /// <item>a step of a file transfer (E1.37-4) needs the SessionID of a transfer (read for each SessionID 1-254 it would be 254 requests,
    /// and it keeps the session of a transfer alive);</item>
    /// <item>TEST_DATA (E1.37-5) asks for a test pattern of a length (read for each length 0-4096 it would be 4097 requests or more),
    /// it is only asked on demand (<see cref="RDM.Device.Module.TestDataModule.RequestPattern"/>).</item>
    /// </list>
    /// </summary>
    private static readonly HashSet<ERDM_Parameter> notReadByIndex = new()
    {
        ERDM_Parameter.TEST_DATA,
        ERDM_Parameter.FTC_INITIATE,
        ERDM_Parameter.FTC_TRANSFER_UPLOAD,
        ERDM_Parameter.FTC_COMMIT,
        ERDM_Parameter.FTC_TRANSFER_DOWNLOAD,
    };

    /// <summary>Whether the indices of <paramref name="parameter"/> may be read packed into PACKED_PID_INDEX (E1.20-2025).</summary>
    protected virtual bool canReadPackedIndex(ERDM_Parameter parameter) => false;
    /// <summary>A value that was read packed (PACKED_PID_INDEX or PACKED_PID_SUB) and stored: no process of the parameter itself ran.</summary>
    protected virtual void OnPackedValueRead(ERDM_Parameter parameter, object index, DataTreeBranch value)
    {
    }

    /// <summary>
    /// Reads the indices <paramref name="indices"/> of <paramref name="parameterBag"/> packed into PACKED_PID_INDEX, a run of following
    /// indices in as few messages as fit, and stores them. The indices read; empty if the device does not answer it (then each index
    /// is asked by itself). A run ends at the first index the device has no value for.
    /// </summary>
    private async Task<HashSet<long>> readPackedIndices(ParameterBag parameterBag, MetadataJSONObjectDefine define, UID uid, SubDevice subDevice, Type indexType, IEnumerable<(long First, long Count)> runs)
    {
        var read = new HashSet<long>();
        var packedBag = new ParameterBag(ERDM_Parameter.PACKED_PID_INDEX, parameterBag.ManufacturerID, parameterBag.DeviceModelID, parameterBag.SoftwareVersionID);
        foreach (var (first, count) in runs)
        {
            long next = first, end = first + count;
            while (next < end && next >= 0 && next <= ushort.MaxValue)
            {
                ushort itemCount = (ushort)Math.Min(end - next, ushort.MaxValue - 1); // 0xFFFF is "all data"
                var request = new GetPackedPidIndexRequest((ushort)parameterBag.PID, (ushort)next, itemCount);
                var ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, subDevice, packedBag,
                    DataTreeBranch.FromObject(request, null, packedBag, ERDM_Command.GET_COMMAND));
                await runPeerToPeerProcess(ptpProcess);
                if (ptpProcess.ResponsePayloadObject.ParsedObject is not RDMPackedPidIndex packed || packed.Pid != (ushort)parameterBag.PID
                    || packed.Entries.Length == 0 || packed.FirstItem != next)
                    break; // a NACK (no more values) or no answer: what is left of the run is asked by itself
                for (int k = 0; k < packed.Entries.Length; k++)
                {
                    long item = packed.FirstItem + k;
                    var value = MetadataFactory.ParseDataToPayload(define, Metadata.JSON.Command.ECommandDublicate.GetResponse, packed.Entries[k]);
                    if (value.IsUnset)
                        continue;
                    object index = Convert.ChangeType(item, indexType);
                    updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(parameterBag.PID, index), value);
                    OnPackedValueRead(parameterBag.PID, index, value);
                    read.Add(item);
                }
                next = packed.FirstItem + packed.Entries.Length;
                await Task.Delay(GlobalTimers.Instance.UpdateDelayBetweenRequests);
            }
        }
        return read;
    }

    /// <summary>The value that names the indices of <paramref name="parameter"/> (e.g. LIST_INTERFACES for INTERFACE_LABEL), read by this cache.</summary>
    internal KeyValuePair<DataTreeObjectDependeciePropertyBag, object> FindOwnDependency(ERDM_Parameter parameter, string name)
    {
        return parameterValuesDependeciePropertyBag?.FirstOrDefault(bag => bag.Key.Parameter == parameter && bag.Key.Command == Metadata.JSON.Command.ECommandDublicate.GetRequest && string.Equals(bag.Key.Name, name)) ?? default;
    }

    /// <summary>The value that names the indices of <paramref name="parameter"/>; a device also finds the ones its device model read.</summary>
    protected virtual KeyValuePair<DataTreeObjectDependeciePropertyBag, object> findDependency(ERDM_Parameter parameter, string name)
    {
        return FindOwnDependency(parameter, name);
    }

    protected async Task<RequestResult> requestGetParameterWithPayload(ParameterBag parameterBag, MetadataJSONObjectDefine define, UID uid, SubDevice subDevice, object i = null)
    {
        if (notReadByIndex.Contains(MetadataFactory.PayloadParameterOf(parameterBag.ManufacturerID, parameterBag.PID)))
            return new RequestResult(0);
        define.GetCommand(Metadata.JSON.Command.ECommandDublicate.GetRequest, out var cmd);
        var req = cmd.Value.GetRequiredProperties();
        if (req.Length == 1 && req[0] is Metadata.JSON.OneOfTypes.IIntegerType intType)
        {
            try
            {
                string name = intType.Name;
                var depBag = findDependency(parameterBag.PID, name);
                object dependecyValue = depBag.Value;
                switch (parameterBag.PID)
                {
                    case ERDM_Parameter.STATUS_MESSAGES:
                        // all messages from ADVISORY up: STATUS_NONE is meant to answer none (most devices answer it empty or with a NACK)
                        i = (byte)ERDM_Status.ADVISORY;
                        break;
                }

                if (i == null)
                {
                    if (dependecyValue == null)
                    {
                        switch (parameterBag.PID)
                        {
                            case ERDM_Parameter.STATUS_ID_DESCRIPTION:
                            case ERDM_Parameter.STATUS_MESSAGES:
                            case ERDM_Parameter.METADATA_PARAMETER_VERSION:
                            case ERDM_Parameter.METADATA_JSON:
                                break;

                            //case ERDM_Parameter.IDENTIFY_ENDPOINT:
                            //case ERDM_Parameter.ENDPOINT_TO_UNIVERSE:
                            //case ERDM_Parameter.ENDPOINT_TIMING:
                            //case ERDM_Parameter.ENDPOINT_LABEL:
                            //case ERDM_Parameter.ENDPOINT_MODE:
                            //case ERDM_Parameter.BINDING_CONTROL_FIELDS:
                            //case ERDM_Parameter.DISCOVERY_STATE:
                            //case ERDM_Parameter.ENDPOINT_RESPONDER_LIST_CHANGE:
                            //case ERDM_Parameter.BACKGROUND_DISCOVERY:
                            //case ERDM_Parameter.RDM_TRAFFIC_ENABLE:
                            //case ERDM_Parameter.ENDPOINT_RESPONDERS:
                            //    if (this.parameterValues.TryGetValue(ERDM_Parameter.ENDPOINT_LIST, out object value))
                            //    {
                            //        if (value is EndpointDescriptor[] endpoints)
                            //            dependecyValue = (ushort)endpoints.Max(ep => ep.EndpointId);
                            //    }
                            //    break;
                            default:
                                Logger?.LogDebug($"No {nameof(dependecyValue)} found for {parameterBag.PID}");
                                dependecyValue = indexCount(intType);
                                break;
                        }
                    }
                    if (dependecyValue != null)
                    {
                        if (!dependecyValue.GetType().IsArray && dependecyValue is IComparable comparable_dependecyValue)
                        {
                            i = intType.GetMinimum();
                            object max = intType.GetMaximum();
                            object count = Convert.ChangeType(0, i.GetType());
                            object dataOutOfRangeMin = Convert.ChangeType(2, i.GetType());
                            bool anyAnswered = false;
                            var otherNacks = new List<string>();
                            if (canReadPackedIndex(parameterBag.PID))
                            {
                                // the indices follow each other from the first: one run, it ends where the device has no more
                                var read = await readPackedIndices(parameterBag, define, uid, subDevice, i.GetType(),
                                    new[] { (Convert.ToInt64(i), Convert.ToInt64(comparable_dependecyValue)) });
                                if (read.Count != 0)
                                    return new RequestResult(0);
                            }
                            void reportWrongNacks()
                            {
                                if (anyAnswered && otherNacks.Count > 0)
                                    reportAnomaly(parameterBag.PID, EParameterAnomaly.WrongNackForMissingIndex, uid,
                                        $"{string.Join(", ", otherNacks.Take(3))}{(otherNacks.Count > 3 ? ", …" : string.Empty)} instead of DATA_OUT_OF_RANGE");
                            }
                            while (comparable_dependecyValue.CompareTo(count) > 0)
                            {
                                // a value out of range is not asked; without counting on, continue would ask forever
                                if (!intType.IsInRange(i))
                                    break;

                                if (((IComparable)max).CompareTo(i) == -1)
                                    return new RequestResult(0);

                                DataTreeBranch dataTreeBranch = new DataTreeBranch(new DataTree(name, 0, i));
                                PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, subDevice, parameterBag, dataTreeBranch);
                                await runPeerToPeerProcess(ptpProcess);
                                // a NACK past the first indexes is the end of the list, whatever its reason: devices answer an index they
                                // do not have with DATA_OUT_OF_RANGE as the standard says, but also with others (GLP FR-1: UNSUPPORTED_COMMAND_CLASS
                                // for CURVE_DESCRIPTION 4..255, the probe asked all 255 and blocked the device for 25 s); a timeout is no answer
                                if (ptpProcess.State == EPeerToPeerProcessState.Failed && !ptpProcess.TimedOut)
                                {
                                    if (ptpProcess.NackReason is ERDM_NackReason reason && reason != ERDM_NackReason.DATA_OUT_OF_RANGE)
                                        otherNacks.Add($"index {i}: {reason}");
                                    if (((IComparable)dataOutOfRangeMin).CompareTo(i) < 0)
                                    {
                                        reportWrongNacks();
                                        return new RequestResult(ptpProcess);
                                    }
                                }
                                else if (ptpProcess.State == EPeerToPeerProcessState.Finished)
                                    anyAnswered = true;
                                if (!ptpProcess.ResponsePayloadObject.IsUnset)
                                    updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ptpProcess.ParameterBag.PID, i), ptpProcess.ResponsePayloadObject);

                                i = intType.IncrementJumpRange(i);
                                if (i is null)
                                    break; // no index after the last range
                                count = intType.Increment(count);
                            }
                            reportWrongNacks();
                        }
                        else
                        {
                            HashSet<long> packedRead = null;
                            if (canReadPackedIndex(parameterBag.PID))
                            {
                                // the indices the list names, in runs of following ones
                                var indices = ((Array)dependecyValue).Cast<object>()
                                    .Select(item => item.GetType().GetProperty(depBag.Key.Property).GetValue(item))
                                    .Where(v => v is not null).ToArray();
                                if (indices.Length != 0)
                                {
                                    var numbers = indices.Select(v => Convert.ToInt64(v)).Distinct().OrderBy(v => v).ToArray();
                                    var runs = new List<(long, long)>();
                                    long start = numbers[0], last = numbers[0];
                                    foreach (var n in numbers.Skip(1))
                                    {
                                        if (n == last + 1) { last = n; continue; }
                                        runs.Add((start, last - start + 1));
                                        start = last = n;
                                    }
                                    runs.Add((start, last - start + 1));
                                    packedRead = await readPackedIndices(parameterBag, define, uid, subDevice, indices[0].GetType(), runs);
                                }
                            }
                            foreach (var item in (Array)dependecyValue)
                            {
                                var type = item.GetType();
                                i = type.GetProperty(depBag.Key.Property).GetValue(item);
                                if (packedRead is not null && i is not null && packedRead.Contains(Convert.ToInt64(i)))
                                    continue;
                                DataTreeBranch dataTreeBranch = new DataTreeBranch(new DataTree(name, 0, i));
                                PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, subDevice, parameterBag, dataTreeBranch);
                                await runPeerToPeerProcess(ptpProcess);
                                if (!ptpProcess.ResponsePayloadObject.IsUnset)
                                    updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ptpProcess.ParameterBag.PID, i), ptpProcess.ResponsePayloadObject);
                            }
                        }
                        return new RequestResult(0);
                    }
                }
                else
                {
                    DataTreeBranch dataTreeBranch = new DataTreeBranch(new DataTree(name, 0, i));
                    PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, uid, subDevice, parameterBag, dataTreeBranch);
                    await runPeerToPeerProcess(ptpProcess);
                    if (!ptpProcess.ResponsePayloadObject.IsUnset && !isQueuedStatusMessagesOfUnsupportedParameter(parameterBag, ptpProcess))
                    {
                        // a queued answer (e.g. SENSOR_VALUE) carries the index it is for in its own payload
                        object index = parameterBag.PID == ERDM_Parameter.QUEUED_MESSAGE || parameterBag.PID == ERDM_Parameter.STATUS_MESSAGES
                            ? indexOfQueuedResponse(ptpProcess.ParameterBag, ptpProcess.ResponsePayloadObject)
                            : i;
                        updateParameterValuesDataTreeBranch(index is null ? new ParameterDataCacheBag(ptpProcess.ParameterBag.PID) : new ParameterDataCacheBag(ptpProcess.ParameterBag.PID, index), ptpProcess.ResponsePayloadObject);
                    }
                    return new RequestResult(ptpProcess);
                }
            }
            catch (Exception e)
            {
                Logger?.LogError(e, $"Failed to get parameter {parameterBag.PID} with Bag: {parameterBag}");
            }
        }
        return new RequestResult(0);
    }


    /// <summary>Forgets every value and its metadata: the device is read again from the start (e.g. with another firmware).</summary>
    protected void clearParameterValues()
    {
        parameterValuesDataTreeBranch?.Clear();
        parameterValuesDependeciePropertyBag?.Clear();
        parameterValues?.Clear();
        parameterMetadataBag?.Clear();
    }

    public void Dispose()
    {
        if (this.IsDisposed || this.IsDisposing)
            return;

        this.IsDisposing = true;

        this.parameterValues.Clear();
        this.parameterValues = null;
        this.parameterValuesDataTreeBranch.Clear();
        this.parameterValuesDataTreeBranch = null;
        this.parameterValuesDependeciePropertyBag.Clear();
        this.parameterValuesDependeciePropertyBag = null;
        this.IsDisposed = true;
        this.IsDisposing = false;
    }

    public class RequestResult
    {
        public readonly byte MessageCounter;
        public readonly EPeerToPeerProcessState State;
        public readonly Exception Exception;

        public RequestResult(PeerToPeerProcess peerToPeerProcess) : this(peerToPeerProcess.MessageCounter, peerToPeerProcess.State)
        {
            Exception = peerToPeerProcess.Exception;
        }
        public RequestResult(byte messageCounter, EPeerToPeerProcessState state)
        {
            MessageCounter = messageCounter;
            State = state;
        }
        public RequestResult(byte messageCounter)
        {
            MessageCounter = messageCounter;
        }
    }
}