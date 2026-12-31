using Microsoft.Extensions.Logging;
using RDMSharp.Extensions;
using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device;
using RDMSharp.RDM.Device.Module;
using RDMSharp.RDM.Device.Module.Generic;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RDMSharp;

public interface IRDMRemoteDevice : IRDMDevice
{
    bool AllDataPulled { get; }
    bool Present { get; }
    DateTime LastSeen { get; }
    ushort Universe { get; }

    Task<bool> SetParameter(ERDM_Parameter parameter, object value = null);
}
public interface IRDMRemoteSubDevice : IRDMRemoteDevice
{
}
public abstract class AbstractRemoteRDMDevice : AbstractRDMDevice, IRDMRemoteDevice
{
    public sealed override bool IsGenerated => false;

    private readonly ConcurrentDictionary<byte, Sensor> sensors = new ConcurrentDictionary<byte, Sensor>();
    public sealed override IReadOnlyDictionary<byte, Sensor> Sensors { get { return sensors.AsReadOnly(); } }
    public sealed override IReadOnlyDictionary<ushort, Slot> Slots { get { return PersonalityModel?.Slots; } }


    private readonly ConcurrentDictionary<int, RDMStatusMessage> statusMessages = new ConcurrentDictionary<int, RDMStatusMessage>();
    public sealed override IReadOnlyDictionary<int, RDMStatusMessage> StatusMessages { get { return statusMessages.AsReadOnly(); } }

    protected ConcurrentQueue<ParameterUpdatedBag> ParameterUpdatedBag = new ConcurrentQueue<ParameterUpdatedBag>();

    private RDMDeviceInfo deviceInfo;
    public override RDMDeviceInfo DeviceInfo { get { return deviceInfo; } }
    private void setDeviceInfo(RDMDeviceInfo info)
    {
        this.deviceInfo = info;
        MetadataFactory.SetModelOfDevice(UID, Subdevice, info);
    }

    private RDMDeviceModel deviceModel;
    public RDMDeviceModel DeviceModel
    {
        get { return deviceModel; }
        private set
        {
            if (deviceModel == value)
                return;
            deviceModel = value;
            OnPropertyChanged(nameof(DeviceModel));
        }
    }
    protected override bool IsParameterSupported(ERDM_Parameter parameter)
    {
        var supportedParameters = DeviceModel?.GetSupportedParameters();
        if (supportedParameters is null)
            return true; // unknown, keep the previous behavior
        return supportedParameters.Any(spm => spm.Parameter == parameter);
    }
    private RDMPersonalityModel personalityModel;
    public RDMPersonalityModel PersonalityModel
    {
        get { return personalityModel; }
        private set
        {
            if (personalityModel == value)
                return;
            personalityModel = value;
            OnPropertyChanged(nameof(PersonalityModel));
        }
    }
    public sealed override IReadOnlyDictionary<ERDM_Parameter, object> ParameterValues
    {
        get
        {
            if (DeviceModel == null)
                return parameterValues.AsReadOnly();

            return DeviceModel.ParameterValues.Where(x => !parameterValues.ContainsKey(x.Key)).Concat(parameterValues).ToDictionary(k => k.Key, v => v.Value).AsReadOnly();
        }
    }
    public sealed override IReadOnlyDictionary<ERDM_Parameter, ParameterMetadata> ParameterMetadataBag
    {
        get
        {
            IReadOnlyDictionary<ERDM_Parameter, ParameterMetadata> deviceModelParameterMetadataBag = null;
            IReadOnlyDictionary<ERDM_Parameter, ParameterMetadata> personalityModelParameterMetadataBag = null;
            if (PersonalityModel is not null)
                personalityModelParameterMetadataBag = PersonalityModel.ParameterMetadataBag.Where(x => !parameterMetadataBag.ContainsKey(x.Key)).ToDictionary(k => k.Key, v => v.Value).AsReadOnly();
            if (DeviceModel is not null)
                deviceModelParameterMetadataBag = DeviceModel.ParameterMetadataBag.Where(x => !parameterMetadataBag.ContainsKey(x.Key) && !(personalityModelParameterMetadataBag?.ContainsKey(x.Key) ?? false)).ToDictionary(k => k.Key, v => v.Value).AsReadOnly();

            if (deviceModelParameterMetadataBag is not null || personalityModelParameterMetadataBag is not null)
                return parameterMetadataBag.Concat(deviceModelParameterMetadataBag ?? Enumerable.Empty<KeyValuePair<ERDM_Parameter, ParameterMetadata>>())
                    .Concat(personalityModelParameterMetadataBag ?? Enumerable.Empty<KeyValuePair<ERDM_Parameter, ParameterMetadata>>())
                    .ToDictionary(k => k.Key, v => v.Value)
                    .AsReadOnly();

            return parameterMetadataBag.AsReadOnly();
        }
    }

    private readonly List<IModule> _modules = new List<IModule>();
    private readonly object _modulesLock = new object();
    /// <summary>A snapshot of the modules: the list changes while the device is initialized (generic modules are added later).</summary>
    public IReadOnlyCollection<IModule> Modules
    {
        get
        {
            lock (_modulesLock)
                return _modules.ToArray();
        }
    }

    private bool allDataPulled;
    public bool AllDataPulled
    {
        get
        {
            return allDataPulled;
        }
        private set
        {
            if (allDataPulled == value)
                return;
            allDataPulled = value;
            OnPropertyChanged(nameof(AllDataPulled));
        }
    }

    /// <summary>
    /// How long a device may be silent before it is lost (<see cref="Present"/>). A device behind a slow link (e.g. a wireless gateway)
    /// can take more than the global time to answer when many devices are asked at once.
    /// </summary>
    protected virtual TimeSpan PresentLostTime => TimeSpan.FromMilliseconds(GlobalTimers.Instance.PresentLostTime);

    /// <summary>
    /// The device is asked whether it is still there when it was silent for this part of <see cref="PresentLostTime"/> (0 to 1). A
    /// request that waits in a long queue (a slow gateway with many devices) needs more time than the rest of the global time gives.
    /// </summary>
    protected virtual double PresentProbeFraction => 0.9;

    /// <summary>
    /// How much longer than the global times the device is asked again (queued messages, parameters); 1 or less: as set. A link that
    /// carries few requests (a wireless gateway with many devices) is not asked again and again by every device.
    /// </summary>
    protected virtual double UpdateTimeFactor => 1;

    private DateTime lastSeen;
    public DateTime LastSeen
    {
        get
        {
            return lastSeen;
        }
        private set
        {
            if (lastSeen == value)
                return;
            lastSeen = value;
            OnPropertyChanged(nameof(LastSeen));
        }
    }

    private DateTime lastSendQueuedMessage;

    private bool present;
    public bool Present
    {
        get
        {
            return present;
        }
        internal set
        {
            if (present == value)
                return;
            present = value;
            OnPropertyChanged(nameof(Present));
        }
    }

    private ushort universe;
    public ushort Universe
    {
        get
        {
            return universe;
        }
        protected set
        {
            if (universe == value)
                return;
            universe = value;
            OnPropertyChanged(nameof(Universe));
        }
    }

    public AbstractRemoteRDMDevice(UID uid) : base(uid)
    {
    }
    public AbstractRemoteRDMDevice(UID uid, SubDevice? subDevice = null) : base(uid, subDevice)
    {
        if (subDevice.HasValue && subDevice.Value.IsBroadcast)
            throw new NotSupportedException("A SubDevice can't be Broadcast.");
    }
    protected override async Task initialize(RDMDeviceInfo deviceInfo = null)
    {
        Logger?.LogDebug($"Remote RDM Device {UID} SubDevice: {Subdevice} initializing.");
        await base.initialize(deviceInfo);
        if (IsDisposed || IsDisposing)
            return;
        GlobalTimers.Instance.PresentUpdateTimerElapsed += Instance_PresentUpdateTimerElapsed;
        ParameterValueAdded += AbstractRDMDevice_ParameterValueAdded;
        ParameterValueChanged += AbstractRDMDevice_ParameterValueChanged;
        ParameterRequested += AbstractRDMDevice_ParameterRequested;
        await requestDeviceInfo(deviceInfo);
        await Task.Delay(100);
        await UpdateModules();
        if (IsDisposed || IsDisposing)
        {
            // disposed meanwhile: maybe before the timer was there
            GlobalTimers.Instance.PresentUpdateTimerElapsed -= Instance_PresentUpdateTimerElapsed;
            return;
        }
        Logger?.LogDebug($"Remote RDM Device {UID} SubDevice: {Subdevice} initialized.");

        RDMSharp.Instance.AddRemoteDeviceToCache(this);
    }

    private Task UpdateModules()
    {
        addMissingModules();
        return Task.CompletedTask;
    }
    /// <summary>
    /// Creating the modules is one step at a time: the device asks for them twice while it is initialized (here once the model is
    /// known, and in <see cref="initialize"/>), with an initialized model both run at once.
    /// </summary>
    private readonly object _moduleCreationLock = new object();
    /// <summary>
    /// Adds the modules that are missing, while the device is initialized and once all data is pulled. A module type that is there
    /// already is not created again: a module can do something when it is created (e.g. set the real time clock, read a menu),
    /// creating it twice did that twice. Devices of one model share the model, while one device fills it another one can see an
    /// incomplete list of supported parameters and get no modules (seen with two devices of the same model).
    /// A generic module is replaced by a written module that now handles its parameter.
    /// </summary>
    private void addMissingModules()
    {
        lock (_moduleCreationLock)
        {
            IReadOnlyCollection<Type> existingTypes;
            lock (_modulesLock)
                existingTypes = this._modules.OfType<IParameterIDModule>().Select(m => m.GetType()).ToList();
            ExtensionsManager.Instance.TryGetMatchingModules(this, existingTypes, out var added);
            added ??= Array.Empty<IParameterIDModule>();
            if (IsDisposed || IsDisposing)
            {
                foreach (var module in added.OfType<IDisposable>())
                    module.Dispose();
                return;
            }

            var replaced = new List<IModule>();
            if (added.Count != 0)
            {
                var covered = new HashSet<ERDM_Parameter>(added.SelectMany(m => m.SupportedParameters));
                lock (_modulesLock)
                {
                    replaced.AddRange(this._modules.OfType<IParameterIDModule>().Where(m => m is IGenericModule or FallbackParameterModule && m.SupportedParameters.Any(covered.Contains)));
                    foreach (var generic in replaced)
                        this._modules.Remove(generic);
                    this._modules.AddRange(added);
                }
                Logger?.LogDebug($"{UID} SubDevice: {Subdevice}: {added.Count} module(s) added, {replaced.Count} generic module(s) replaced");
                foreach (var module in replaced.OfType<IDisposable>())
                    module.Dispose();
                foreach (var module in added.OfType<AbstractParameterIDModule>())
                    module.ApplyCachedValues();
                OnPropertyChanged(nameof(Modules));
            }
            addGenericModules();
        }
    }    /// <summary>
    /// Adds a generic module (built from the define) for every simple supported parameter that no module handles yet,
    /// and a <see cref="FallbackParameterModule"/> for every other one, so every parameter has a module.
    /// Called again when all data is pulled: some devices report parameters later (e.g. a list of private parameters).
    /// </summary>
    private void addGenericModules()
    {
        IReadOnlyCollection<IParameterIDModule> created;
        IReadOnlyCollection<IParameterIDModule> replaced;
        lock (_modulesLock)
        {
            created = GenericModuleFactory.CreateMissing(this, this._modules.OfType<IParameterIDModule>(), out replaced);
            foreach (var module in replaced)
                this._modules.Remove(module);
            this._modules.AddRange(created);
        }
        if (created.Count == 0)
            return;
        var generic = created.OfType<IGenericModule>().ToList();
        var fallback = created.OfType<FallbackParameterModule>().ToList();
        if (generic.Count != 0)
            Logger?.LogDebug($"{UID} SubDevice: {Subdevice}: {generic.Count} generic module(s): {string.Join(", ", generic.Select(m => $"{m.Parameter} ({m.GetType().Name.Split('`')[0]})"))}");
        if (fallback.Count != 0)
            Logger?.LogDebug($"{UID} SubDevice: {Subdevice}: {fallback.Count} fallback module(s): {string.Join(", ", fallback.Select(m => $"0x{(ushort)m.Parameter:X4}{(m.IsManufacturerInternal ? " (internal)" : "")}"))}");
        foreach (var module in replaced.OfType<IDisposable>())
            module.Dispose();
        foreach (var module in created.OfType<AbstractParameterIDModule>())
            module.ApplyCachedValues();
        OnPropertyChanged(nameof(Modules));
    }
    /// <summary>
    /// Adds modules that another module builds while it runs, e.g. one module per entry of a menu the device describes itself
    /// (a module does not need an RDM parameter of its own, see <see cref="IModule"/>). A module that is already there is not added twice.
    /// The device disposes them with its other modules.
    /// </summary>
    public void AddModules(IEnumerable<IModule> modules)
    {
        List<IModule> added;
        lock (_modulesLock)
        {
            added = modules.Where(m => m is not null && !this._modules.Contains(m)).ToList();
            this._modules.AddRange(added);
        }
        if (added.Count == 0)
            return;
        Logger?.LogDebug($"{UID} SubDevice: {Subdevice}: {added.Count} module(s) added: {string.Join(", ", added.Select(m => m.Name))}");
        OnPropertyChanged(nameof(Modules));
    }
    /// <summary>Takes modules added by <see cref="AddModules"/> away again and disposes them.</summary>
    public void RemoveModules(IEnumerable<IModule> modules)
    {
        List<IModule> removed;
        lock (_modulesLock)
        {
            removed = modules.Where(m => m is not null && this._modules.Contains(m)).ToList();
            foreach (var module in removed)
                this._modules.Remove(module);
        }
        if (removed.Count == 0)
            return;
        foreach (var module in removed.OfType<IDisposable>())
            module.Dispose();
        OnPropertyChanged(nameof(Modules));
    }

    private void disposeModules()
    {
        lock (_modulesLock)
        {
            // a copy: a module can take modules it added away when it is disposed (RemoveModules)
            foreach (var module in this._modules.OfType<IDisposable>().ToList())
                module.Dispose();
            this._modules.Clear();
        }
    }

    /// <summary>The device was present and got lost: when it is back DEVICE_INFO is read again.</summary>
    private bool lostOnce;
    private async void Instance_PresentUpdateTimerElapsed(object sender, EventArgs e)
    {
        try // async void: an escaping exception would terminate the host application
        {
            bool result = DateTime.UtcNow - lastSeen < PresentLostTime;

            if (!result)
            {

                _ = updateParameters();
                await Task.Delay(1000);
                result = DateTime.UtcNow - lastSeen < PresentLostTime;
            }

            if (result && lostOnce)
            {
                // back (e.g. after a restart with another firmware): who it is now
                lostOnce = false;
                _ = Task.Run(refreshDeviceInfo);
            }
            else if (!result && present)
                lostOnce = true;
            Present = result;
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: error in Instance_PresentUpdateTimerElapsed");
        }
    }

    private async void DeviceModel_Initialized(object sender, EventArgs e)
    {
        try // async void: an escaping exception would terminate the host application
        {
            deviceModel.Initialized -= DeviceModel_Initialized;
            deviceModel.ParameterValueAdded -= DeviceModel_ParameterValueAdded;
            await getPersonalityModelAndCollectAllParameters();
            await collectParameters();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: error in DeviceModel_Initialized");
        }
    }
    /// <summary>Who the device is, so a log entry with only the UID can be matched to a product.</summary>
    private void logIdentity()
    {
        if (Logger is null || !Logger.IsEnabled(LogLevel.Information))
            return;
        var values = GetAllParameterValues();
        string text(ERDM_Parameter parameter) => values.TryGetValue(parameter, out object value) && value is string s ? $"'{s}'" : "-";
        var info = DeviceInfo;
        Logger.LogInformation($"Remote RDM Device {UID} SubDevice: {Subdevice}: {text(ERDM_Parameter.MANUFACTURER_LABEL)} {text(ERDM_Parameter.DEVICE_MODEL_DESCRIPTION)} " +
            $"(Model 0x{info?.DeviceModelId:X4}), Software {text(ERDM_Parameter.SOFTWARE_VERSION_LABEL)} (0x{info?.SoftwareVersionId:X8}), Label {text(ERDM_Parameter.DEVICE_LABEL)}");
    }
    private async Task collectParameters()
    {
        if (IsDisposed || IsDisposing)
            return;
        await collectAllParametersOnRoot();
        if (IsDisposed || IsDisposing)
            return;
        await scanSubDevices();
        addMissingModules();
        AllDataPulled = true;
        logIdentity();
        GlobalTimers.Instance.ParameterUpdateTimerElapsed += Instance_ParameterUpdateTimerElapsed;
        // disposed while it was read: a device nobody has any more would go on asking and take the messages, which are told only once, from its successor
        if (IsDisposed || IsDisposing)
            GlobalTimers.Instance.ParameterUpdateTimerElapsed -= Instance_ParameterUpdateTimerElapsed;
    }

    /// <summary>
    /// The device is not of its model any more (<see cref="RDMDeviceModel.IsModelOf"/>): another software version (e.g. after a
    /// firmware update), another number of personalities or sensors, another category. Not while it is read for the first time.
    /// </summary>
    private bool isAnotherModel(RDMDeviceInfo info)
    {
        var model = deviceModel;
        return info is not null && model?.DeviceInfo is not null && AllDataPulled && Volatile.Read(ref readingAgain) == 0
            && !model.IsModelOf(UID, Subdevice, info);
    }

    private int readingAgain;
    /// <summary>
    /// Reads the device again from the start with the model of <paramref name="info"/>: its supported parameters, values, sensors,
    /// sub devices and modules are those of another software. The model of the old software stays known for other devices with it.
    /// </summary>
    private async Task readAgainAsAnotherModel(RDMDeviceInfo info)
    {
        if (Interlocked.Exchange(ref readingAgain, 1) == 1)
            return;
        try
        {
            Logger?.LogInformation($"{UID} SubDevice: {Subdevice}: software 0x{deviceModel?.DeviceInfo?.SoftwareVersionId:X8} -> 0x{info.SoftwareVersionId:X8} " +
                $"(model 0x{info.DeviceModelId:X4}), reading the device again");
            GlobalTimers.Instance.ParameterUpdateTimerElapsed -= Instance_ParameterUpdateTimerElapsed;
            await updateSenaphoreSlim.WaitAsync(); // a running update ends first
            try
            {
                AllDataPulled = false;
                var old = deviceModel;
                if (old is not null)
                {
                    old.Initialized -= DeviceModel_Initialized;
                    old.ParameterValueAdded -= DeviceModel_ParameterValueAdded;
                }
                disposeModules();
                OnPropertyChanged(nameof(Modules));
                removeSubDevices();
                unansweredRequests.Clear();
                lock (parameterUpdatedBagLock)
                    while (ParameterUpdatedBag.TryDequeue(out _)) { }
                sensors.Clear();
                OnPropertyChanged(nameof(Sensors));
                clearParameterValues();
                PersonalityModel = null;
                DeviceModel = null;
            }
            finally
            {
                updateSenaphoreSlim.Release();
            }
            if (IsDisposed || IsDisposing)
                return;
            await requestDeviceInfo(info);
            addMissingModules();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: could not read the device again");
        }
        finally
        {
            Interlocked.Exchange(ref readingAgain, 0);
        }
    }

    private void removeSubDevices()
    {
        if (!this.Subdevice.IsRoot || this.SubDevices_Internal is null)
            return;
        foreach (var subDevice in this.SubDevices_Internal.Where(sd => !sd.Subdevice.IsRoot).ToList())
        {
            this.SubDevices_Internal.Remove(subDevice);
            subDevice.Dispose();
        }
        OnPropertyChanged(nameof(SubDevices));
    }

    private async Task scanSubDevices()
    {
        if (DeviceInfo.SubDeviceCount == 0)
            return;
        if (!this.Subdevice.IsRoot)
            return;

        ushort foundSubDevices = 0;
        ushort currentID = 0;
        var dict = new Dictionary<SubDevice, RDMDeviceInfo>();
        while (foundSubDevices < DeviceInfo.SubDeviceCount)
        {
            currentID++;
            if (currentID > 512)
                break;

            PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, UID, new SubDevice(currentID), new ParameterBag(ERDM_Parameter.DEVICE_INFO));
            await runPeerToPeerProcess(ptpProcess);
            if (ptpProcess.ResponsePayloadObject.ParsedObject is RDMDeviceInfo _deviceInfo)
            {
                foundSubDevices++;
                var subDevice = createSubDevice(UID, ptpProcess.SubDevice);
                this.SubDevices_Internal.Add(subDevice);
                dict.Add(ptpProcess.SubDevice, _deviceInfo);
            }
            await Task.Delay(GlobalTimers.Instance.UpdateDelayBetweenRequests);
        }
        foreach (AbstractRemoteRDMDevice sd in this.SubDevices_Internal)
        {
            if (sd.Subdevice.IsRoot)
                continue;
            sd.RootDevice = this;
            _ = sd.performInitialize(dict[sd.Subdevice]);
        }
    }

    protected abstract IRDMRemoteSubDevice createSubDevice(UID uid, SubDevice subDevice);

    #region Requests

    private async Task requestDeviceInfo(RDMDeviceInfo deviceInfo = null)
    {
        DataTreeBranch? rpl;
        if (deviceInfo == null)
        {
            // asked again until the device answers (it may still start up), each time a bit later, and not any more once it is disposed
            int retryDelay = 1000;
            while (true)
            {
                if (IsDisposed || IsDisposing)
                    return;
                PeerToPeerProcess ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, UID, Subdevice, new ParameterBag(ERDM_Parameter.DEVICE_INFO));
                await runPeerToPeerProcess(ptpProcess);
                if (IsDisposed || IsDisposing)
                    return;
                rpl = ptpProcess.ResponsePayloadObject;
                if (rpl?.ParsedObject is RDMDeviceInfo _deviceInfo)
                {
                    setDeviceInfo(_deviceInfo);
                    updateParameterValuesDependeciePropertyBag(ERDM_Parameter.DEVICE_INFO, ptpProcess.ResponsePayloadObject);
                    updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ERDM_Parameter.DEVICE_INFO), ptpProcess.ResponsePayloadObject);
                    await getDeviceModelAndCollectAllParameters();
                    break;
                }
                await Task.Delay(retryDelay);
                retryDelay = Math.Min(retryDelay * 2, 30000);
            }
        }
        else
        {
            rpl = DataTreeBranch.FromObject(deviceInfo, null, ERDM_Command.GET_COMMAND_RESPONSE, ERDM_Parameter.DEVICE_INFO);
            setDeviceInfo(deviceInfo);
            updateParameterValuesDependeciePropertyBag(ERDM_Parameter.DEVICE_INFO, rpl.Value);
            updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ERDM_Parameter.DEVICE_INFO), rpl.Value);
            await getDeviceModelAndCollectAllParameters();
        }
        if (DeviceModel is null)
        {

        }
    }
    #region Requests without an answer
    /// <summary>
    /// A request that got no answer: either the device is silent for this parameter (it answered everything else, so it does not
    /// support it and ignores it, a faulty implementation), or it was not reachable (or too busy) and the request is only missed.
    /// </summary>
    private sealed class UnansweredRequest
    {
        public bool IsSilent;
        public DateTime LastTry = DateTime.UtcNow;
        public int Attempts;
    }
    // An entry of a list (it has an index), or a parameter the device answered before, is not taken for a parameter the device ignores:
    // a lost answer can happen to every request. It is only asked for rarely when it got no answer this often in a row.
    private const int MAX_ATTEMPTS_OF_AN_ENTRY = 3;
    // the parameters the device answered (an ACK or a NACK): they are no parameters the device ignores
    private readonly ConcurrentDictionary<ERDM_Parameter, byte> answeredParameters = new();
    private readonly ConcurrentDictionary<(ERDM_Parameter Parameter, object Index), UnansweredRequest> unansweredRequests = new();

    protected override async Task OnProcessTimedOut(PeerToPeerProcess process)
    {
        // A SET without an answer says nothing about the support, DEVICE_INFO is the question itself and the queued messages are polled anyway.
        if (process.Command != ERDM_Command.GET_COMMAND || IsDisposed || IsDisposing)
            return;
        var parameter = process.ParameterBag.PID;
        if (parameter == ERDM_Parameter.DEVICE_INFO || parameter == ERDM_Parameter.QUEUED_MESSAGE || parameter == ERDM_Parameter.STATUS_MESSAGES)
            return;

        // What does the missing answer mean? A device that answers DEVICE_INFO right after it is alive and ignores this parameter.
        // A device that does not answer that either is not reachable or too busy: that is nothing to blame the parameter for.
        bool alive = await probeAlive(UID, Subdevice);
        var key = (parameter, process.RequestIndex);
        var unanswered = unansweredRequests.GetOrAdd(key, _ => new UnansweredRequest());
        unanswered.LastTry = DateTime.UtcNow;
        if (!alive)
        {
            Logger?.LogInformation($"{UID}: {parameter} got no answer and the device is not reachable, it is asked again later");
            return;
        }

        unanswered.Attempts++;
        if (key.Item2 is null && !answeredParameters.ContainsKey(parameter))
        {
            // The device never answered this parameter, but answers everything else. The model is told, it is flagged when it is confirmed
            // (see SupportedParameterMetadata.IsSilent).
            unanswered.IsSilent = true;
            deviceModel?.ReportSilent(parameter, UID);
            reportAnomaly(parameter, EParameterAnomaly.Silent, UID, "no answer (no NACK), the device answers everything else");
            Logger?.LogInformation($"{UID}: {parameter} got no answer, the device answers everything else: it ignores the parameter");
        }
        else if (unanswered.Attempts >= MAX_ATTEMPTS_OF_AN_ENTRY)
        {
            // it answered before (or it is an entry of a list): a lost answer says nothing about the model, so nothing is reported
            unanswered.IsSilent = true;
        }
    }
    protected override void OnProcessAnswered(PeerToPeerProcess process)
    {
        var parameter = process.ParameterBag.PID;
        answeredParameters.TryAdd(parameter, 0);
        unansweredRequests.TryRemove((parameter, process.RequestIndex), out _);
        // The answer of any device withdraws what was reported about the parameter, not only the one of the device that reported it:
        // a parameter that is answered is not ignored.
        deviceModel?.ReportAnswered(parameter, process.Command == ERDM_Command.GET_COMMAND);

        if (parameter == ERDM_Parameter.SENSOR_VALUE && process.ResponsePayloadObject.ParsedObject is RDMSensorValue sensorValue)
            updateSensor(sensorValue);

        if (process.Command == ERDM_Command.SET_COMMAND && process.State == PeerToPeerProcess.EPeerToPeerProcessState.Finished && !process.NackReason.HasValue)
            afterSet(parameter);

        if (process.NackReason == ERDM_NackReason.UNKNOWN_PID)
            removeModulesNotSupported(parameter);

        // a manufacturer specific reason has no meaning without its text: asked for once (NACK_DESCRIPTION, E1.20-2025)
        if (process.NackReason is ERDM_NackReason nack && parameter != ERDM_Parameter.NACK_DESCRIPTION)
        {
            if (NackDescriptionModule.IsManufacturerSpecific(nack))
                manufacturerNackReasons.TryAdd(nack, 0);
            nackDescriptionModule()?.Learn(nack);
        }
    }

    private readonly ConcurrentDictionary<ERDM_NackReason, byte> manufacturerNackReasons = new();
    /// <summary>The manufacturer specific NACK reasons the device answered with so far (also those before its modules were made).</summary>
    internal IEnumerable<ERDM_NackReason> ManufacturerNackReasons => manufacturerNackReasons.Keys;

    private NackDescriptionModule nackDescriptionModule()
    {
        lock (_modulesLock)
            return this._modules.OfType<NackDescriptionModule>().FirstOrDefault();
    }

    /// <summary>
    /// The modules are created from SUPPORTED_PARAMETERS before the device answered their parameters. A device can list a parameter
    /// and still answer it with UNKNOWN_PID (the model then takes it as not supported, see <see cref="SupportedParameterMetadata.HandleNack"/>):
    /// a module none of whose parameters the device supports is taken away again (e.g. FACTORY_DEFAULTS of a device that lists it,
    /// but does not know it). A module that still has a supported parameter stays (e.g. the sensors without RECORD_SENSORS).
    /// </summary>
    private void removeModulesNotSupported(ERDM_Parameter parameter)
    {
        var supported = this.DeviceModel?.GetSupportedParameters()?.Select(spm => spm.Parameter).ToHashSet();
        if (supported is null || supported.Contains(parameter))
            return; // the model did not take it as not supported (e.g. not listed at all)
        List<IParameterIDModule> removed;
        lock (_modulesLock)
        {
            removed = this._modules.OfType<IParameterIDModule>()
                .Where(m => m.SupportedParameters.Contains(parameter) && !m.SupportedParameters.Any(supported.Contains))
                .ToList();
            foreach (var module in removed)
                this._modules.Remove(module);
        }
        if (removed.Count == 0)
            return;
        Logger?.LogDebug($"{UID} SubDevice: {Subdevice}: {parameter} answered with UNKNOWN_PID, module(s) taken away: {string.Join(", ", removed.Select(m => m.Name))}");
        foreach (var module in removed.OfType<IDisposable>())
            module.Dispose();
        OnPropertyChanged(nameof(Modules));
    }

    #region Reading again after a change
    /// <summary>
    /// SETs that change no setting of the device: they do not take it away from its factory defaults.
    /// </summary>
    private static readonly HashSet<ERDM_Parameter> notASetting = new()
    {
        ERDM_Parameter.IDENTIFY_DEVICE,
        ERDM_Parameter.FACTORY_DEFAULTS,
        ERDM_Parameter.RESET_DEVICE,
        ERDM_Parameter.RECORD_SENSORS,
        ERDM_Parameter.SENSOR_VALUE,
        ERDM_Parameter.CLEAR_STATUS_ID,
        ERDM_Parameter.STATUS_ID_DESCRIPTION,
        ERDM_Parameter.QUEUED_MESSAGE,
        ERDM_Parameter.DISC_MUTE,
        ERDM_Parameter.DISC_UN_MUTE,
        ERDM_Parameter.DISC_UNIQUE_BRANCH,
        ERDM_Parameter.CAPTURE_PRESET,
        ERDM_Parameter.PRESET_PLAYBACK,
        ERDM_Parameter.SELF_TEST_DESCRIPTION,
        ERDM_Parameter.PERFORM_SELFTEST,
    };

    /// <summary>The device needs this long after FACTORY_DEFAULTS until it has its new values (some restart): a second round of reading then.</summary>
    private static readonly TimeSpan factoryDefaultsSettleTime = TimeSpan.FromSeconds(5);

    /// <summary>
    /// What a successful SET changes on the device beside the parameter itself is read again at once, not with the next regular update
    /// (every parameter is read again only after <see cref="GlobalTimers.NonQueuedUpdateTime"/>, 60 s):
    /// <list type="bullet">
    /// <item>FACTORY_DEFAULTS: all values (the device set them back), now and once more after a few seconds.</item>
    /// <item>a setting (DMX address, personality, label, ...): FACTORY_DEFAULTS, the device is not at its defaults any more.</item>
    /// <item>DMX address and personality: DEVICE_INFO (address, personality, footprint).</item>
    /// </list>
    /// </summary>
    private void afterSet(ERDM_Parameter parameter)
    {
        try
        {
            if (parameter == ERDM_Parameter.FACTORY_DEFAULTS)
            {
                Logger?.LogDebug($"{UID}: factory defaults set, reading all values again");
                _ = Task.Run(async () =>
                {
                    await refreshAll();
                    await Task.Delay(factoryDefaultsSettleTime);
                    await refreshAll();
                });
                return;
            }
            if (!notASetting.Contains(parameter) && isSupported(ERDM_Parameter.FACTORY_DEFAULTS))
                RefreshSoon(ERDM_Parameter.FACTORY_DEFAULTS);
            if (parameter is ERDM_Parameter.DMX_START_ADDRESS or ERDM_Parameter.DMX_PERSONALITY)
                _ = Task.Run(refreshDeviceInfo);
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: could not read again after a SET of {parameter}");
        }
    }

    private bool isSupported(ERDM_Parameter parameter)
        => this.DeviceModel?.GetSupportedNonBlueprintParameters()?.Any(spm => spm.Parameter == parameter) ?? false;

    /// <summary>
    /// Reads <paramref name="parameters"/> again as soon as possible (with all their entries, e.g. of every sensor), instead of with
    /// the next regular update.
    /// </summary>
    public void RefreshSoon(params ERDM_Parameter[] parameters)
    {
        var due = new HashSet<ERDM_Parameter>(parameters);
        lock (parameterUpdatedBagLock)
        {
            refreshCount++;
            foreach (var parameter in due)
                refreshOfParameter[parameter] = refreshCount;
            var tempQueue = new ConcurrentQueue<ParameterUpdatedBag>();
            while (ParameterUpdatedBag.TryDequeue(out var item))
            {
                if (due.Contains(item.Parameter))
                    tempQueue.Enqueue(new ParameterUpdatedBag(item.Parameter, item.Index, DateTime.MinValue));
                else
                    tempQueue.Enqueue(item);
            }
            // a parameter not read so far (not in the queue): it is read with the next update as well
            foreach (var parameter in due)
                if (!tempQueue.Any(b => b.Parameter == parameter))
                    tempQueue.Enqueue(new ParameterUpdatedBag(parameter, null, DateTime.MinValue));
            // the due ones first
            foreach (var item in tempQueue.Where(b => b.Timestamp == DateTime.MinValue).Concat(tempQueue.Where(b => b.Timestamp != DateTime.MinValue)))
                ParameterUpdatedBag.Enqueue(item);
        }
        updateSoon();
    }

    /// <summary>All values again: every parameter of the regular update (due at once), DEVICE_INFO, and what got no answer so far.</summary>
    private async Task refreshAll()
    {
        foreach (var unanswered in unansweredRequests.Values.Where(u => !u.IsSilent))
            unanswered.LastTry = DateTime.MinValue;
        await refreshDeviceInfo();
        RefreshSoon(ParameterUpdatedBag.Select(b => b.Parameter).Distinct().ToArray());
    }

    /// <summary>DEVICE_INFO again (DMX address, personality and footprint are in it).</summary>
    private async Task refreshDeviceInfo()
    {
        try
        {
            var ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, UID, Subdevice, new ParameterBag(ERDM_Parameter.DEVICE_INFO));
            await runPeerToPeerProcess(ptpProcess);
            if (ptpProcess.ResponsePayloadObject.ParsedObject is RDMDeviceInfo info)
            {
                setDeviceInfo(info);
                updateParameterValuesDependeciePropertyBag(ERDM_Parameter.DEVICE_INFO, ptpProcess.ResponsePayloadObject);
                updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ERDM_Parameter.DEVICE_INFO), ptpProcess.ResponsePayloadObject);
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: could not read DEVICE_INFO again");
        }
    }

    private int updateRequested;
    /// <summary>Runs the update now (not with the next tick of the timer); if it is running already, once more when it ends.</summary>
    private void updateSoon()
    {
        Interlocked.Exchange(ref updateRequested, 1);
        _ = Task.Run(async () =>
        {
            try
            {
                await updateParameters();
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex, $"{UID}: error in updateSoon");
            }
        });
    }
    #endregion

    /// <summary>
    /// A sensor value that was read: given to its sensor every time, also when it is the same as before. The cache raises its value events only
    /// for a change; a sensor that shows the same temperature for minutes is still read (a chart gets its points, the time of the last reading is right).
    /// </summary>
    private void updateSensor(RDMSensorValue sensorValue)
    {
        if (sensorValue.SensorId == byte.MaxValue) // the answer to "all sensors" (broadcast), as the standard says: no sensor of its own
            return;
        var sensor = sensors.GetOrAdd(sensorValue.SensorId, (a) => new Sensor(a));
        if (deviceModel?.GetSensorDefinitions()?.FirstOrDefault(a => a.SensorId == sensorValue.SensorId) is RDMSensorDefinition sd)
            sensor.UpdateDescription(sd);
        sensor.UpdateValue(sensorValue);
    }
    protected override bool canReadPackedIndex(ERDM_Parameter parameter) => deviceModel?.CanReadPacked(ERDM_Parameter.PACKED_PID_INDEX, parameter) ?? false;
    // CONTROLLER_FLAG_SUPPORT is a parameter of the root: a sub device uses what its root says
    protected override ERDM_ControllerFlags controllerFlags()
        => (Subdevice.IsRoot ? deviceModel : RootDevice?.deviceModel)?.ControllerFlags ?? ERDM_ControllerFlags.None;
    protected override void OnPackedValueRead(ERDM_Parameter parameter, object index, DataTreeBranch value)
    {
        if (parameter == ERDM_Parameter.SENSOR_VALUE && value.ParsedObject is RDMSensorValue sensorValue)
            updateSensor(sensorValue);
    }

    #region PACKED_PID_SUB
    /// <summary>The root of a sub device: it reads a parameter of all its sub devices at once (PACKED_PID_SUB, E1.20-2025).</summary>
    internal AbstractRemoteRDMDevice RootDevice { get; private set; }

    private sealed class PackedSubRound
    {
        public DateTime Time;
        public readonly ConcurrentDictionary<ushort, byte[]> Entries = new();
    }
    /// <summary>How long the answer of one PACKED_PID_SUB is kept for the sub devices that did not ask yet.</summary>
    private static readonly TimeSpan packedSubKeepTime = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<(ERDM_Parameter, ushort), PackedSubRound> packedSubRounds = new();
    private readonly SemaphoreSlim packedSubSemaphore = new SemaphoreSlim(1);

    /// <summary>
    /// The parameter data of a GET of <paramref name="parameter"/> of the sub device <paramref name="subDevice"/>, read packed by this root
    /// together with the sub devices after it; each answer is given once. <c>null</c> if it can not be read packed.
    /// </summary>
    internal async Task<byte[]> ReadPackedSub(ERDM_Parameter parameter, ushort subDevice, ushort index = 0)
    {
        if (!this.Subdevice.IsRoot || !(deviceModel?.CanReadPacked(ERDM_Parameter.PACKED_PID_SUB, parameter) ?? false))
            return null;
        await packedSubSemaphore.WaitAsync();
        try
        {
            var key = (parameter, index);
            if (packedSubRounds.TryGetValue(key, out var round) && DateTime.UtcNow - round.Time < packedSubKeepTime
                && round.Entries.TryRemove(subDevice, out var kept))
                return kept;

            var packedBag = new ParameterBag(ERDM_Parameter.PACKED_PID_SUB, UID.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
            var request = new GetPackedPidSubRequest((ushort)parameter, index, subDevice, GetPackedPidSubRequest.ALL_SUBDEVICES);
            var ptpProcess = new PeerToPeerProcess(ERDM_Command.GET_COMMAND, UID, SubDevice.Root, packedBag,
                DataTreeBranch.FromObject(request, null, packedBag, ERDM_Command.GET_COMMAND));
            await runPeerToPeerProcess(ptpProcess);
            if (ptpProcess.ResponsePayloadObject.ParsedObject is not RDMPackedPidSub packed || packed.Pid != (ushort)parameter)
                return null;
            round = new PackedSubRound { Time = DateTime.UtcNow };
            foreach (var entry in packed.Entries)
                round.Entries[entry.SubDevice] = entry.ParameterData;
            packedSubRounds[key] = round;
            return round.Entries.TryRemove(subDevice, out var data) ? data : null;
        }
        catch (Exception e)
        {
            Logger?.LogError(e, $"{UID}: PACKED_PID_SUB of {parameter} failed");
            return null;
        }
        finally
        {
            packedSubSemaphore.Release();
        }
    }

    /// <summary>A GET without request data of a sub device, answered by its root packed into PACKED_PID_SUB. False if not.</summary>
    private async Task<bool> tryReadPackedSub(ParameterBag parameterBag, MetadataJSONObjectDefine define)
    {
        if (this.Subdevice.IsRoot || RootDevice is not AbstractRemoteRDMDevice root || define?.GetResponse is null)
            return false;
        var data = await root.ReadPackedSub(parameterBag.PID, this.Subdevice.ID);
        if (data is null)
            return false;
        var value = MetadataFactory.ParseDataToPayload(define, Metadata.JSON.Command.ECommandDublicate.GetResponse, data);
        if (value.IsUnset)
            return false;
        updateParameterValuesDependeciePropertyBag(parameterBag.PID, value);
        updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(parameterBag.PID), value);
        OnPackedValueRead(parameterBag.PID, null, value);
        return true;
    }
    #endregion

    private bool isSubscribedSensor(byte sensor)
    {
        QueuedMessageSensorSubscribeModule module;
        lock (_modulesLock)
            module = this._modules.OfType<QueuedMessageSensorSubscribeModule>().FirstOrDefault();
        return module?.IsSubscribed(sensor) ?? false;
    }
    private bool isParked(ERDM_Parameter parameter, object index)
    {
        return unansweredRequests.ContainsKey((parameter, index));
    }
    /// <summary>
    /// Asks again for what got no answer: a silent parameter now and then (does it answer by now?), what was missed because the device was not reachable
    /// sooner. The outcome is handled like the one of every request: an answer ends it, no answer is classified again.
    /// </summary>
    private async Task retryUnansweredRequests()
    {
        if (deviceModel is not null)
            await deviceModel.RetryMissed(UID, Subdevice);

        foreach (var pair in unansweredRequests.ToArray())
        {
            int interval = pair.Value.IsSilent ? GlobalTimers.Instance.SilentParameterRetryInterval : GlobalTimers.Instance.MissedRequestRetryInterval;
            if (DateTime.UtcNow - pair.Value.LastTry < TimeSpan.FromMilliseconds(interval))
                continue;
            pair.Value.LastTry = DateTime.UtcNow;
            await requestParameter(pair.Key.Parameter, pair.Key.Index);
            await Task.Delay(GlobalTimers.Instance.UpdateDelayBetweenRequests);
        }
    }
    #endregion

    private async Task requestParameters()
    {
        foreach (var silent in this.DeviceModel?.GetSilentParameters() ?? Array.Empty<SupportedParameterMetadata>())
            unansweredRequests.TryAdd((silent.Parameter, null), new UnansweredRequest { IsSilent = true });

        var parameters = this.DeviceModel?.GetSupportedNonBlueprintParameters().Select(spm => spm.Parameter);
        if (parameters == null)
            return;
        // a parameter read per index (e.g. INTERFACE_LABEL) learns its indices from a list read without one (LIST_INTERFACES):
        // the ones without a request payload first, whatever order the device lists them in
        parameters = parameters.OrderBy(p => hasGetRequestPayload(p) ? 1 : 0).ToArray();

        foreach (ERDM_Parameter parameter in parameters)
        {
            switch (parameter)
            {
                case ERDM_Parameter.DEVICE_INFO:
                    // read already: again with the regular update, a firmware update (with a restart) changes it
                    UpdateParameterUpdatedBag(parameter, null);
                    continue;
                case ERDM_Parameter.QUEUED_MESSAGE:
                    tryAddParameterMetadata(parameter);
                    continue;
                case ERDM_Parameter.STATUS_MESSAGES:
                    await requestParameter(parameter, ERDM_Status.ADVISORY);
                    continue;
            }
            tryAddParameterMetadata(parameter);
            await requestParameter(parameter);
            await Task.Delay(GlobalTimers.Instance.UpdateDelayBetweenRequests);
        }
    }
    /// <summary>A list read once per device model (e.g. LIST_INTERFACES) names the indices of the parameters read per device.</summary>
    protected override KeyValuePair<DataTreeObjectDependeciePropertyBag, object> findDependency(ERDM_Parameter parameter, string name)
    {
        var own = base.findDependency(parameter, name);
        if (own.Value is not null || deviceModel is null)
            return own;
        return deviceModel.FindOwnDependency(parameter, name);
    }

    private bool hasGetRequestPayload(ERDM_Parameter parameter)
    {
        try
        {
            var define = MetadataFactory.GetDefine(new ParameterBag(parameter, this.DeviceModel.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId));
            return define?.GetRequest.HasValue == true && !define.GetRequest.Value.GetIsEmpty();
        }
        catch (DefineNotFoundException)
        {
            return false;
        }
    }
    private async Task requestParameter(ERDM_Parameter parameter, object payload = null)
    {
        try
        {
            ParameterBag parameterBag = new ParameterBag(parameter, this.DeviceModel.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
            MetadataJSONObjectDefine define;
            try
            {
                define = MetadataFactory.GetDefine(parameterBag);
            }
            catch (DefineNotFoundException)
            {
                // ESTA-range PID the device lists, but there is no define for it (e.g. a draft or reserved PID)
                define = null;
            }
            if (define == null)
            {
                ConcurrentDictionary<object, object> pd = null;
                if (this.deviceModel.ParameterValues.TryGetValue(ERDM_Parameter.PARAMETER_DESCRIPTION, out var obj))
                    pd = obj as ConcurrentDictionary<object, object>;

                if ((pd?.TryGetValue((ushort)parameter, out var desc) ?? false) && desc is RDMParameterDescription pDesc)
                {
                    if (pDesc.CommandClass.HasFlag(ERDM_CommandClass.GET))
                        await requestGetParameterWithEmptyPayload(parameterBag, define, UID, Subdevice);
                }
            }
            if (define?.GetRequest.HasValue ?? false)
            {
                if (define.GetRequest.Value.GetIsEmpty())
                {
                    if (!await tryReadPackedSub(parameterBag, define))
                        await requestGetParameterWithEmptyPayload(parameterBag, define, UID, Subdevice);
                }
                else
                    await requestGetParameterWithPayload(parameterBag, define, UID, Subdevice, payload);
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex);
        }
    }
    public async Task RequestParameter(ERDM_Command command, ERDM_Parameter parameter)
    {
        ParameterBag parameterBag = new ParameterBag(parameter, this.UID.ManufacturerID, this.deviceInfo.DeviceModelId, this.deviceInfo.SoftwareVersionId);

        PeerToPeerProcess ptpProcess = new PeerToPeerProcess(command, this.UID, this.Subdevice, parameterBag);
        await runPeerToPeerProcess(ptpProcess);
        if (!ptpProcess.ResponsePayloadObject.IsUnset)
        {
            updateParameterValuesDependeciePropertyBag(ptpProcess.ParameterBag.PID, ptpProcess.ResponsePayloadObject);
            updateParameterValuesDataTreeBranch(new ParameterDataCacheBag(ptpProcess.ParameterBag.PID), ptpProcess.ResponsePayloadObject);
        }
    }
    public async Task<object> RequestParameterWithPayload(ERDM_Command command, ERDM_Parameter parameter, object payload)
    {
        ParameterBag parameterBag = new ParameterBag(parameter, this.UID.ManufacturerID, this.deviceInfo.DeviceModelId, this.deviceInfo.SoftwareVersionId);
        DataTreeBranch dataTreeBranch = DataTreeBranch.FromObject(payload, null, parameterBag, command);

        PeerToPeerProcess ptpProcess = new PeerToPeerProcess(command, this.UID, this.Subdevice, parameterBag, dataTreeBranch);
        // like every request of the device: in the metadata of the parameter (its history, how it ended) and with the flags of the controller
        await runPeerToPeerProcess(ptpProcess);
        if (ptpProcess.State == PeerToPeerProcess.EPeerToPeerProcessState.Finished)
            return ptpProcess.ResponsePayloadObject.ParsedObject ?? ptpProcess.ResponsePayloadObject;

        return null;
    }

    private readonly SemaphoreSlim updateSenaphoreSlim = new SemaphoreSlim(1);
    private async Task updateParameters()
    {
        var supportedParameters = this.DeviceModel?.GetSupportedNonBlueprintParameters();
        if (IsDisposed || IsDisposing)
            return;
        if (supportedParameters is null || Volatile.Read(ref readingAgain) == 1)
            return; // the device is read again from the start

        if (updateSenaphoreSlim.CurrentCount == 0)
            return; // running: a request meanwhile (updateRequested) runs it once more when it ends

        await updateSenaphoreSlim.WaitAsync();
        Interlocked.Exchange(ref updateRequested, 0);
        try
        {
            await retryUnansweredRequests();
            await requestQueuedMessages();
            var loopDetectionCache = new HashSet<ParameterUpdatedBag>();
            while (!IsDisposed && !IsDisposing && tryPeekParameterUpdatedBag(out ParameterUpdatedBag bag, out int refreshes))
            {
                TimeSpan updateTime = TimeSpan.FromMilliseconds(GlobalTimers.Instance.NonQueuedUpdateTime);
                //if (bag.Parameter.GetAttribute<ParameterUpdateTimeAttribute>() is ParameterUpdateTimeAttribute attribute)
                //    updateTime = TimeSpan.FromMilliseconds(attribute.Milliseconds);
                if ((supportedParameters.FirstOrDefault(spm => spm.Parameter == bag.Parameter)?.ParameterUpdateTimeMilliseconds is int milliseconds) && milliseconds >= 0)
                    updateTime = TimeSpan.FromMilliseconds(milliseconds);
                if (GlobalTimers.Instance.ParameterUpdateTimeLimit >= 0 && updateTime.TotalMilliseconds > GlobalTimers.Instance.ParameterUpdateTimeLimit)
                    updateTime = TimeSpan.FromMilliseconds(GlobalTimers.Instance.ParameterUpdateTimeLimit);
                // a sensor whose value comes by queued messages (QUEUED_MESSAGE_SENSOR_SUBSCRIBE) is polled only as a fallback
                if (bag.Parameter == ERDM_Parameter.SENSOR_VALUE && bag.Index is byte sensor && isSubscribedSensor(sensor))
                    updateTime = TimeSpan.FromMilliseconds(Math.Max(updateTime.TotalMilliseconds, GlobalTimers.Instance.SubscribedSensorUpdateTime));
                if (UpdateTimeFactor > 1)
                    updateTime = TimeSpan.FromMilliseconds(updateTime.TotalMilliseconds * UpdateTimeFactor);

                if (loopDetectionCache.Any(b => b.Parameter == bag.Parameter && b.Index == bag.Index))
                    return;

                bool performRequestToDetectIsStillConnected = ((DateTime.UtcNow - this.lastSeen).TotalMilliseconds / PresentLostTime.TotalMilliseconds) >= PresentProbeFraction;

                if (!performRequestToDetectIsStillConnected)
                    if (DateTime.UtcNow - bag.Timestamp < updateTime)
                    {
                        moveToTheEnd(bag);

                        loopDetectionCache.Add(bag);
                        continue;
                    }

                loopDetectionCache.Add(bag);

                var cts = new CancellationTokenSource();
                cts.CancelAfter(TimeSpan.FromMilliseconds(GlobalTimers.Instance.ParameterUpdateTimerInterval));
                var task = Task.Run(async () =>
                {
                    Stopwatch sw = new Stopwatch();
                    sw?.Restart();
                    if (!isParked(bag.Parameter, bag.Index))
                        await requestParameter(bag.Parameter, bag.Index);
                    sw?.Stop();
                    Logger?.LogTrace($"Parameter update for {bag.Parameter} with index {bag.Index} took {sw.ElapsedMilliseconds}ms");

                    UpdateParameterUpdatedBag(bag.Parameter, bag.Index, refreshes);
                }, cts.Token);
                await task;

                if (task.IsCompletedSuccessfully)
                    await Task.Delay(GlobalTimers.Instance.UpdateDelayBetweenNonQueuedUpdateRequests);
                else
                    Logger?.LogTrace(task.Exception, $"Parameter update for {bag.Parameter} with index {bag.Index} failed: {task.Exception?.Message}");
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex);
        }
        finally
        {
            updateSenaphoreSlim.Release();
            // asked for while it ran (e.g. a SET): once more (in finally, the loop also ends with a return)
            if (Interlocked.Exchange(ref updateRequested, 0) == 1)
                updateSoon();
        }
    }

    private async Task requestQueuedMessages()
    {
        // the queued messages of a device are fetched at its root, also those of its sub devices: a device answers a request to a
        // sub device for the root (sub device 0), the answer belongs to no request of the sub device, which is asked again and
        // again and seems lost
        if (!Subdevice.IsRoot)
            return;
        var supportedParameters = this.deviceModel?.GetSupportedNonBlueprintParameters();
        if (supportedParameters?.FirstOrDefault(spm => spm.Parameter == ERDM_Parameter.QUEUED_MESSAGE)?.IsSupported ?? false)
        {
            if (DateTime.UtcNow - lastSendQueuedMessage < TimeSpan.FromMilliseconds(GlobalTimers.Instance.QueuedUpdateTime * Math.Max(1, UpdateTimeFactor)))
                return;
            ParameterBag parameterBag = new ParameterBag(ERDM_Parameter.QUEUED_MESSAGE, this.DeviceModel.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
            var define = MetadataFactory.GetDefine(parameterBag);
            if (define.GetRequest.HasValue)
            {
                List<byte> backlog = new List<byte>();
                byte mc = 0;
                do
                {
                    var cts = new CancellationTokenSource();
                    cts.CancelAfter(TimeSpan.FromMilliseconds(GlobalTimers.Instance.ParameterUpdateTimerInterval));
                    var task = Task.Run(async () =>
                    {
                        lastSendQueuedMessage = DateTime.UtcNow;

                        Stopwatch sw = new Stopwatch();
                        sw?.Restart();
                        var result = await requestGetParameterWithPayload(parameterBag, define, UID, Subdevice, ERDM_Status.ADVISORY);
                        mc = result.MessageCounter;
                        backlog.Add(mc);
                        sw?.Stop();
                        if (result.State == PeerToPeerProcess.EPeerToPeerProcessState.Failed)
                            return;
                        Logger?.LogTrace($"Queued Parameter update took {sw.ElapsedMilliseconds}ms for {mc} messages.");
                    }, cts.Token);
                    await task;

                    if (task.IsCompletedSuccessfully)
                        await Task.Delay(GlobalTimers.Instance.UpdateDelayBetweenQueuedUpdateRequests);
                    else
                    {
                        Logger?.LogTrace(task.Exception, $"Queue Parameter update failed: {task.Exception?.Message}");
                        return;
                    }

                    if (Last5AreEquals(backlog))
                    {
                        Logger?.LogTrace(task.Exception, $"Queue Parameter Returned five times the same MessageCount({mc}), probably bad Firmware from Manufacturer");
                        reportAnomaly(ERDM_Parameter.QUEUED_MESSAGE, EParameterAnomaly.QueuedMessageCounterStuck, UID, $"message count stays {mc}");
                        return;
                    }
                }
                while (mc != 0 && !IsDisposed && !IsDisposing);
                return;
            }
        }
        static bool Last5AreEquals(List<byte> list)
        {
            if (list == null || list.Count < 5)
                return false;

            var last = list[list.Count - 1];

            for (int i = list.Count - 5; i < list.Count; i++)
            {
                if (list[i] != last)
                    return false;
            }

            return true;
        }
    }

    #endregion
    private async Task getDeviceModelAndCollectAllParameters()
    {
        if (deviceModel != null)
            return;
        deviceModel = RDMDeviceModel.getDeviceModel(UID, Subdevice, DeviceInfo, new Func<RDMMessage, Task>(RDMSharp.Instance.SendMessage));

        if (!deviceModel.IsInitialized)
            while (deviceModel.IsInitializing)
                await Task.Delay(3000);

        if (!deviceModel.IsInitialized)
        {
            deviceModel.Initialized += DeviceModel_Initialized;
            deviceModel.ParameterValueAdded += DeviceModel_ParameterValueAdded;
            if (!deviceModel.IsInitializing)
            {
                // the model is initialized by the first device that can: if this one does not answer (not reachable, or too busy) it is tried again
                await deviceModel.Initialize(UID, Subdevice);
                while (!deviceModel.IsInitialized && !IsDisposed && !IsDisposing)
                {
                    await Task.Delay(GlobalTimers.Instance.MissedRequestRetryInterval);
                    while (deviceModel.IsInitializing)
                        await Task.Delay(100);
                    if (!deviceModel.IsInitialized)
                        await deviceModel.Initialize(UID, Subdevice);
                }
            }
            else
                InvkoeDeviceModelParameterValueAdded();
        }
        else
        {
            InvkoeDeviceModelParameterValueAdded();
            await collectParameters();
        }

        if (deviceModel is null)
        {

        }
        void InvkoeDeviceModelParameterValueAdded()
        {
            foreach (var item in this.deviceModel.ParameterValues)
                base.InvokeParameterValueAdded(new ParameterValueAddedEventArgs(item.Key, item.Value));
        }
    }

    private void DeviceModel_ParameterValueAdded(object sender, ParameterValueAddedEventArgs e)
    {
        base.InvokeParameterValueAdded(e);
    }

    private async Task collectAllParametersOnRoot()
    {
        await requestParameters();
    }

    private async Task getPersonalityModelAndCollectAllParameters(byte? personalityId = null)
    {
        if (personalityId is null)
        {
            personalityId = DeviceInfo.Dmx512CurrentPersonality;
            if (parameterValues.TryGetValue(ERDM_Parameter.DMX_PERSONALITY, out object value) && value is RDMDMXPersonality personality)
                personalityId = personality.CurrentPersonality;
        }
        if (personalityId is null)
            return; // a device without personalities: no personality model, the parameters are collected all the same

        var model = DeviceModel.getPersonalityModel(this, personalityId.Value);
        PersonalityModel = model;
        if (model is not null && !model.IsInitialized)
            await model.Initialize();
    }

    private async void AbstractRDMDevice_ParameterValueAdded(object sender, ParameterValueAddedEventArgs e)
    {
        try // async void: an escaping exception would terminate the host application
        {
            switch (e.Parameter)
            {
                case ERDM_Parameter.DMX_PERSONALITY:
                    if (DeviceModel.IsInitialized)
                    {
                        if (e.Value is RDMDMXPersonality personality)
                            await getPersonalityModelAndCollectAllParameters(personality.CurrentPersonality);
                    }
                    break;
                // SENSOR_VALUE: every answer goes to its sensor (see OnProcessAnswered), not only a changed value
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: error in AbstractRDMDevice_ParameterValueAdded");
        }
    }
    private async void AbstractRDMDevice_ParameterValueChanged(object sender, ParameterValueChangedEventArgs e)
    {
        try // async void: an escaping exception would terminate the host application
        {
            switch (e.Parameter)
            {
                case ERDM_Parameter.DEVICE_INFO:
                    // also from a queued message or the regular update, not only from a request of DEVICE_INFO itself
                    if (e.NewValue is RDMDeviceInfo info)
                        setDeviceInfo(info);
                    if (isAnotherModel(this.DeviceInfo))
                    {
                        _ = Task.Run(() => readAgainAsAnotherModel(this.DeviceInfo));
                        break;
                    }
                    if (this.PersonalityModel?.PersonalityID != this.DeviceInfo.Dmx512CurrentPersonality)
                        goto case ERDM_Parameter.DMX_PERSONALITY;
                    break;
                case ERDM_Parameter.DMX_PERSONALITY:
                    if (DeviceModel.IsInitialized)
                        await getPersonalityModelAndCollectAllParameters();
                    break;
                // SENSOR_VALUE: every answer goes to its sensor (see OnProcessAnswered), not only a changed value
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: error in AbstractRDMDevice_ParameterValueChanged");
        }
    }
    private void AbstractRDMDevice_ParameterRequested(object sender, ParameterRequestedEventArgs e)
    {
        LastSeen = DateTime.UtcNow;
        UpdateParameterUpdatedBag(e.Parameter, e.Index);
    }
    protected internal override void reportAnomaly(ERDM_Parameter parameter, EParameterAnomaly kind, UID uid, string detail)
    {
        base.reportAnomaly(parameter, kind, uid, detail);
        deviceModel?.ReportAnomaly(parameter, kind, uid, detail);
    }

    protected internal override bool isListedOrRequired(ERDM_Parameter parameter) => deviceModel?.isListedOrRequired(parameter) ?? false;

    private readonly object parameterUpdatedBagLock = new object();
    /// <summary>Counts the calls of <see cref="RefreshSoon"/>, and which one a parameter was marked by last.</summary>
    private int refreshCount;
    private readonly Dictionary<ERDM_Parameter, int> refreshOfParameter = new();

    /// <param name="refreshes">How many times <see cref="RefreshSoon"/> was called so far.</param>
    private bool tryPeekParameterUpdatedBag(out ParameterUpdatedBag bag, out int refreshes)
    {
        lock (parameterUpdatedBagLock)
        {
            refreshes = refreshCount;
            return ParameterUpdatedBag.TryPeek(out bag);
        }
    }
    /// <summary>Moves the first entry to the end, if it is still <paramref name="bag"/> (it can be marked as due meanwhile).</summary>
    private void moveToTheEnd(ParameterUpdatedBag bag)
    {
        lock (parameterUpdatedBagLock)
            if (ParameterUpdatedBag.TryPeek(out var first) && first.Parameter == bag.Parameter && Equals(first.Index, bag.Index) && first.Timestamp == bag.Timestamp)
            {
                ParameterUpdatedBag.TryDequeue(out _);
                ParameterUpdatedBag.Enqueue(bag);
            }
    }
    /// <summary>
    /// The parameter was read. An entry that is marked to be read again (<see cref="RefreshSoon"/>) stays due, unless it was read by a request
    /// that started after the mark: an answer that was under way before (e.g. from before a SET) can hold the old value.
    /// </summary>
    /// <param name="refreshes">The number of <see cref="RefreshSoon"/> calls when the request started; null if that is not known.</param>
    private void UpdateParameterUpdatedBag(ERDM_Parameter parameter, object index, int? refreshes = null)
    {
        if (!Constants.BLUEPRINT_MODEL_PARAMETERS.Contains(parameter) && !Constants.BLUEPRINT_MODEL_PERSONALITY_PARAMETERS.Contains(parameter))
        {
            lock (parameterUpdatedBagLock)
            {
                bool due = false;
                var tempQueue = new Queue<ParameterUpdatedBag>();
                while (ParameterUpdatedBag.TryDequeue(out var item))
                    if (item.Parameter == parameter && Equals(item.Index, index))
                        due |= item.Timestamp == DateTime.MinValue;
                    else
                        tempQueue.Enqueue(item);
                while (tempQueue.TryDequeue(out var item))
                    ParameterUpdatedBag.Enqueue(item);

                if (due && refreshes.HasValue)
                    due = refreshOfParameter.TryGetValue(parameter, out int refresh) && refresh > refreshes.Value;
                ParameterUpdatedBag.Enqueue(due ? new ParameterUpdatedBag(parameter, index, DateTime.MinValue) : new ParameterUpdatedBag(parameter, index));
            }
        }
    }

    public async Task<bool> SetParameter(ERDM_Parameter parameter, object value = null)
    {
        try
        {
            ParameterBag parameterBag = new ParameterBag(parameter, this.DeviceModel.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
            var define = MetadataFactory.GetDefine(parameterBag);
            if (define.SetRequest.HasValue)
            {
                if (define.SetRequest.Value.GetIsEmpty())
                    return await requestSetParameterWithEmptyPayload(parameterBag, define, UID, Subdevice);
                else
                    return await requestSetParameterWithPayload(parameterBag, define, UID, Subdevice, value);
            }
        }
        catch (Exception e)
        {
            Logger?.LogError(e, $"{UID}: Failed to set {parameter} to {value}");
        }
        return false;
    }

    protected sealed override async Task OnResponseMessage(RDMMessage rdmMessage)
    {
        LastSeen = DateTime.UtcNow;

        if (rdmMessage?.ResponseType == ERDM_ResponseType.NACK_REASON)
            this.deviceModel?.handleNACKReason(rdmMessage);

        await base.OnResponseMessage(rdmMessage);
    }

    /// <summary>The same value as <see cref="GetAllParameterValues"/> gives (the device model first, then the personality model, then the device), without merging all of them.</summary>
    public sealed override bool TryGetParameterValue(ERDM_Parameter parameter, out object value)
    {
        if (this.DeviceModel is not null)
        {
            if (this.DeviceModel.ParameterValues.TryGetValue(parameter, out value))
                return true;
            if (this.PersonalityModel?.ParameterValues.TryGetValue(parameter, out value) == true)
                return true;
        }
        return this.parameterValues.TryGetValue(parameter, out value);
    }

    public sealed override IReadOnlyDictionary<ERDM_Parameter, object> GetAllParameterValues()
    {

        IReadOnlyDictionary<ERDM_Parameter, object> res = null;
        if (this.DeviceModel is not null)
            res = this.DeviceModel.ParameterValues;
        if (this.PersonalityModel is not null)
            res = res.Concat(this.PersonalityModel.ParameterValues)
                .ToLookup(x => x.Key, x => x.Value)
                .ToDictionary(x => x.Key, g => g.First()); ;
        if (res is not null)
            return res.Concat(this.ParameterValues)
                .ToLookup(x => x.Key, x => x.Value)
                .ToDictionary(x => x.Key, g => g.First());
        else
            return base.GetAllParameterValues();
    }


    private async void Instance_ParameterUpdateTimerElapsed(object sender, EventArgs e)
    {
        try // async void: an escaping exception would terminate the host application
        {
            await updateParameters();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"{UID}: error in Instance_ParameterUpdateTimerElapsed");
        }
    }

    public override string ToString()
    {
        return $"{base.ToString()} {this.DeviceModel}";
    }
    protected sealed override void OnDispose()
    {
        GlobalTimers.Instance.PresentUpdateTimerElapsed -= Instance_PresentUpdateTimerElapsed;
        GlobalTimers.Instance.ParameterUpdateTimerElapsed -= Instance_ParameterUpdateTimerElapsed;
        try
        {
            disposeModules();
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
        try
        {
            onDispose();
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
        ParameterValueAdded -= AbstractRDMDevice_ParameterValueAdded;
        ParameterValueChanged -= AbstractRDMDevice_ParameterValueChanged;
        ParameterRequested -= AbstractRDMDevice_ParameterRequested;
    }
    protected abstract void onDispose();


}