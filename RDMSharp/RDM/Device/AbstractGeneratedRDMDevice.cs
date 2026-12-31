using Microsoft.Extensions.Logging;
using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using static RDMSharp.RDMSharp;

[assembly: InternalsVisibleTo("RDMSharpTests")]
namespace RDMSharp;

public abstract class AbstractGeneratedRDMDevice : AbstractRDMDevice
{
    public sealed override bool IsGenerated => true;
    public abstract bool SupportQueued { get; }

    private HashSet<ERDM_Parameter> _parameters;
    public IReadOnlySet<ERDM_Parameter> Parameters
    {
        get => _parameters;
        private set
        {
            if (_parameters == value)
                return;
            _parameters = value.ToHashSet();
            this.OnPropertyChanged();
        }
    }

    #region DeviceInfoStuff
    public abstract EManufacturer ManufacturerID { get; }
    public abstract ushort DeviceModelID { get; }
    public abstract ERDM_ProductCategoryCoarse ProductCategoryCoarse { get; }
    public abstract ERDM_ProductCategoryFine ProductCategoryFine { get; }

    public uint SoftwareVersionID
    {
        get
        {
            var softwareVersionModule = this.Modules.OfType<SoftwareVersionModule>().FirstOrDefault();
            return softwareVersionModule?.SoftwareVersionId ?? 0;
        }
    }
    public IReadOnlyCollection<GeneratedPersonality> Personalities { get { return dmxPersonalityModule?.Personalities.OfType<GeneratedPersonality>().ToList().AsReadOnly() ?? Array.Empty<GeneratedPersonality>().AsReadOnly(); } }
    public sealed override IReadOnlyDictionary<byte, Sensor> Sensors { get { return sensorsModule?.Sensors; } }
    public sealed override IReadOnlyDictionary<ushort, Slot> Slots { get { return slotsModule?.Slots; } }
    public sealed override RDMDeviceInfo DeviceInfo { get { return deviceInfoModule?.DeviceInfo; } }

    public ushort? DMXAddress
    {
        get
        {
            if (dmxStartAddressModule is null)
                return null;

            return dmxStartAddressModule.DMXAddress;
        }
        set
        {
            if (dmxStartAddressModule is null)
                return;
            if (dmxStartAddressModule.DMXAddress == value)
                return;

            dmxStartAddressModule.DMXAddress = value;
            this.OnPropertyChanged(nameof(this.DMXAddress));
        }
    }

    public byte? CurrentPersonalityId
    {
        get
        {
            return dmxPersonalityModule?.CurrentPersonality?.ID;
        }
        set
        {
            if (dmxPersonalityModule is null || value is null)
                return;
            if (dmxPersonalityModule.CurrentPersonality?.ID == value)
                return;

            Task.Run(async () =>
            {
                await dmxPersonalityModule.SetPersonality(value.Value);
                this.OnPropertyChanged(nameof(this.CurrentPersonalityId));
            }).GetAwaiter().GetResult();
        }
    }
    #endregion

    public sealed override IReadOnlyDictionary<int, RDMStatusMessage> StatusMessages { get { return statusMessageModule?.StatusMessages; } }

    private readonly ConcurrentDictionary<UID, ControllerCommunicationCache> controllerCommunicationCache = new ConcurrentDictionary<UID, ControllerCommunicationCache>();
    private readonly ConcurrentDictionary<UID, OverflowCacheBag> overflowCacheBags = new ConcurrentDictionary<UID, OverflowCacheBag>();

    private readonly IReadOnlyCollection<IModule> _modules;
    public IReadOnlyCollection<IModule> Modules { get => _modules; }

    protected readonly DeviceInfoModule deviceInfoModule;
    protected readonly IdentifyDeviceModule identifyDeviceModule;
    protected readonly DMX_StartAddressModule dmxStartAddressModule;
    protected readonly DMX_PersonalityModule dmxPersonalityModule;
    protected readonly SlotsModule slotsModule;
    protected readonly SensorsModule sensorsModule;
    protected readonly StatusMessagesModule statusMessageModule;

    private bool discoveryMuted;
    public bool DiscoveryMuted
    {
        get
        {
            return discoveryMuted;
        }
        private set
        {
            if (discoveryMuted == value)
                return;
            discoveryMuted = value;
            OnPropertyChanged(nameof(DiscoveryMuted));
        }
    }

    public bool Identify
    {
        get
        {
            return identifyDeviceModule.Identify ?? false;
        }
        set
        {
            if (string.Equals(identifyDeviceModule.Identify, value))
                return;

            identifyDeviceModule.Identify = value;
            this.OnPropertyChanged();
        }
    }

    private readonly bool _initialized = false;

    protected AbstractGeneratedRDMDevice(UID uid, IRDMDevice[] subDevices = null, IReadOnlyCollection<IModule> modules = null) : this(uid, SubDevice.Root, subDevices, modules)
    {
    }
    protected AbstractGeneratedRDMDevice(UID uid, SubDevice subDevice, IReadOnlyCollection<IModule> modules = null) : this(uid, subDevice, null, modules)
    {
    }
    private AbstractGeneratedRDMDevice(UID uid, SubDevice subDevice, IRDMDevice[] subDevices = null, IReadOnlyCollection<IModule> modules = null) : base(uid, subDevice, subDevices)
    {
        if (!((ushort)ManufacturerID).Equals(uid.ManufacturerID))
            throw new Exception($"{uid.ManufacturerID} not match the {ManufacturerID}");

        List<IModule> moduleList = new List<IModule>();
        // only the root receives the requests: it answers for its sub-devices (they share its UID) and passes them the requests
        // addressed to them, so no request is answered twice
        if (subDevice.IsRoot)
            RDMSharp.Instance.RequestReceivedEvent += Instance_RequestReceivedEvent;
        try
        {
            identifyDeviceModule = new IdentifyDeviceModule();
            moduleList.Add(identifyDeviceModule);

            if (modules is not null)
                moduleList.AddRange(modules);

            deviceInfoModule = new DeviceInfoModule();
            moduleList.Add(deviceInfoModule);
            _modules = moduleList.AsReadOnly();
            dmxStartAddressModule = _modules.OfType<DMX_StartAddressModule>().FirstOrDefault();
            dmxPersonalityModule = _modules.OfType<DMX_PersonalityModule>().FirstOrDefault();
            slotsModule = _modules.OfType<SlotsModule>().FirstOrDefault();
            sensorsModule = _modules.OfType<SensorsModule>().FirstOrDefault();
            statusMessageModule = _modules.OfType<StatusMessagesModule>().FirstOrDefault();
            dmxPersonalityModule?.PropertyChanged += DmxPersonalityModule_PropertyChanged;

            var _params = new HashSet<ERDM_Parameter>();

            if (SupportQueued)
                _params.Add(ERDM_Parameter.QUEUED_MESSAGE);

            _params.Add(ERDM_Parameter.SUPPORTED_PARAMETERS);

            foreach (IParameterIDModule module in _modules.OfType<IParameterIDModule>())
                foreach (var parameter in module.SupportedParameters)
                    _params.Add(parameter);

            Parameters = _params;

            foreach (AbstractParameterIDModule aModule in _modules.OfType<AbstractParameterIDModule>())
                aModule.SetGeneratedParentDevice(this);

            trySetParameter(ERDM_Parameter.SUPPORTED_PARAMETERS, Parameters.ToArray());

            _initialized = true;
        }
        catch
        {
            // a device that can not be built must not stay registered: it would answer requests (e.g. discovery)
            RDMSharp.Instance.RequestReceivedEvent -= Instance_RequestReceivedEvent;
            foreach (var module in moduleList.OfType<IDisposable>())
            {
                try
                {
                    module.Dispose();
                }
                catch (Exception e)
                {
                    Logger?.LogError(e);
                }
            }
            throw;
        }
    }

    private void DmxPersonalityModule_PropertyChanged(object sender, PropertyChangedEventArgs e)//Remove after Refactoring to Modules
    {
        OnPropertyChanged(e.PropertyName);
    }

    protected bool trySetParameter(ERDM_Parameter parameter, object value)
    {
        if (!this.Parameters.Contains(parameter))
            throw new NotSupportedException($"The Parameter: {parameter}, is not Supported");

        setParameterValue(parameter, value);
        return true;
    }
    public bool TrySetParameter(ERDM_Parameter parameter, object value, bool throwException = true)
    {

        if (!this.Parameters.Contains(parameter))
        {
            if (throwException)
                throw new NotSupportedException($"The Device not support the Parameter: {parameter}");
            return false;
        }

        switch (parameter)
        {
            case ERDM_Parameter.DMX_START_ADDRESS:
            case ERDM_Parameter.DEVICE_LABEL:
                if (throwException)
                    throw new NotSupportedException($"You have no permission to set the Parameter: {parameter}, use the public Propertys to set them");
                return false;

            case ERDM_Parameter.DEVICE_INFO:
            case ERDM_Parameter.DEVICE_MODEL_DESCRIPTION:
            case ERDM_Parameter.MANUFACTURER_LABEL:
            case ERDM_Parameter.QUEUED_MESSAGE:
            case ERDM_Parameter.SUPPORTED_PARAMETERS:
            case ERDM_Parameter.SLOT_DESCRIPTION:
            case ERDM_Parameter.SLOT_INFO:
            case ERDM_Parameter.DEFAULT_SLOT_VALUE:
            case ERDM_Parameter.SENSOR_DEFINITION:
            case ERDM_Parameter.SENSOR_VALUE:
                if (throwException)
                    throw new NotSupportedException($"The Protocoll not allow to set the Parameter: {parameter}");
                return false;
        }

        var parameterBag = new ParameterBag(parameter, UID.ManufacturerID, DeviceInfo?.DeviceModelId, DeviceInfo?.SoftwareVersionId);
        var define = MetadataFactory.GetDefine(parameterBag);
        if (define != null)
        {
            if (!define.SetRequest.HasValue)
            {
                if (throwException)
                    throw new NotSupportedException($"The Protocoll not allow to set the Parameter: {parameter}");
                return false;
            }

            try
            {
                if (!define.SetRequest.HasValue)
                    throw new NotSupportedException($"The Protocoll not allow to set the Parameter: {parameter}");
                else
                {
                    byte[] data = MetadataFactory.ParsePayloadToData(define, Metadata.JSON.Command.ECommandDublicate.SetRequest, DataTreeBranch.FromObject(value, null, parameterBag, ERDM_Command.SET_COMMAND)).First();
                    var branch = MetadataFactory.ParseDataToPayload(define, Metadata.JSON.Command.ECommandDublicate.SetRequest, data);
                    // the value has to come back unchanged through the define (the branch is the tree of the payload, the value is its parsed object)
                    var obj = branch.ParsedObject ?? (branch.Children?.Length == 1 ? branch.Children[0].Value : null);
                    if (!object.Equals(value, obj))
                        return false;
                }
            }
            catch (Exception e)
            {
                Logger?.LogError(e, string.Empty);
                return false;
            }
        }

        return this.trySetParameter(parameter, value);
    }
    protected sealed override void OnPropertyChanged([CallerMemberName] string property = null)
    {
        switch (property)
        {
            case nameof(DeviceInfo):
                MetadataFactory.SetModelOfDevice(UID, Subdevice, this.DeviceInfo);
                trySetParameter(ERDM_Parameter.DEVICE_INFO, this.DeviceInfo);
                trySetParameter(ERDM_Parameter.BOOT_SOFTWARE_VERSION_ID, this.DeviceInfo.SoftwareVersionId);
                break;
                //case nameof(CurrentPersonality):
                //    var slots = Personalities.First(p => p.ID == this.CurrentPersonality).Slots.Count;
                //    var slotInfos = new RDMSlotInfo[slots];
                //    var slotDesc = new ConcurrentDictionary<object, object>();
                //    var slotDefault = new RDMDefaultSlotValue[slots];
                //    foreach (var s in Personalities.First(p => p.ID == this.CurrentPersonality).Slots)
                //    {
                //        Slot slot = s.Value;
                //        slotInfos[slot.SlotId] = new RDMSlotInfo(slot.SlotId, slot.Type, slot.Category);
                //        slotDesc.TryAdd(slot.SlotId, new RDMSlotDescription(slot.SlotId, slot.Description));
                //        slotDefault[slot.SlotId] = new RDMDefaultSlotValue(slot.SlotId, slot.DefaultValue);
                //    }
                //    trySetParameter(ERDM_Parameter.SLOT_INFO, slotInfos);
                //    trySetParameter(ERDM_Parameter.SLOT_DESCRIPTION, slotDesc);
                //    trySetParameter(ERDM_Parameter.DEFAULT_SLOT_VALUE, slotDefault);
                //    break;
        }
        base.OnPropertyChanged(property);
    }


    public bool SetParameter(ERDM_Parameter parameter, object value = null)
    {
        setParameterValue(parameter, value);
        return true;
    }
    internal void setParameterValue(ERDM_Parameter parameter, object value, object index = null)
    {
        bool notNew = false;
        if (value is null)
        {
            parameterValues.TryRemove(parameter, out object oldValue);
            return;
        }
        bool raiseAddedEvent = false;
        bool raiseUpdatedEvent = false;
        object ov = null;
        parameterValues.AddOrUpdate(parameter, (_) =>
        {
            try
            {
                return value;
            }
            finally
            {
                raiseAddedEvent = true;
            }
        }, (o, p) =>
        {
            try
            {
                ov = p;
                if (object.Equals(ov, value) && value is not ConcurrentDictionary<object, object>)
                    notNew = true;
                return value;
            }
            finally
            {
                raiseUpdatedEvent = true;
            }
        });

        try
        {
            if (notNew)
                return;
            if (parameter != ERDM_Parameter.SLOT_DESCRIPTION)
            {
                updateParameterBag(parameter, index);
                return;
            }
            if (value is ConcurrentDictionary<object, object> dict)
            {
                foreach (var p in dict)
                    updateParameterBag(parameter, p.Key);
            }
            return;
        }
        finally
        {
            if (raiseAddedEvent)
                InvokeParameterValueAdded(new ParameterValueAddedEventArgs(parameter, value, index));
            if (raiseUpdatedEvent)
                InvokeParameterValueChanged(new ParameterValueChangedEventArgs(parameter, value, ov, index));
        }
    }

    private void Instance_RequestReceivedEvent(object sender, RequestReceivedEventArgs e)
    {
        if (!this.Subdevice.IsRoot || IsDisposing || IsDisposed)
            return;
        if (!(e.Request.DestUID.IsBroadcast || e.Request.DestUID == UID) || e.Request.Command.HasFlag(ERDM_Command.RESPONSE))
            return;

        // the root passes a request for a sub-device (or all of them) on, see processRequestMessage
        RDMMessage response = processRequestMessage(e.Request);
        if (response is null)
            return; // another device may answer: the answer of this device is only written when it has one

        if (e.Request.Command != ERDM_Command.DISCOVERY_COMMAND)
            e.Response = response;
        else if (response.Command == ERDM_Command.DISCOVERY_COMMAND_RESPONSE)
            RDMSharp.Instance.SendMessage(response);
    }

    protected async Task OnReceiveRDMMessage(RDMMessage rdmMessage)
    {
        if ((rdmMessage.DestUID.IsBroadcast || rdmMessage.DestUID == UID) && !rdmMessage.Command.HasFlag(ERDM_Command.RESPONSE))
        {
            if (rdmMessage.SubDevice.IsBroadcast || rdmMessage.SubDevice == this.Subdevice)
                await RDMSharp.Instance.SendMessage(processRequestMessage(rdmMessage));
        }
    }
    protected sealed override async Task OnResponseMessage(RDMMessage rdmMessage)
    {
        await OnReceiveRDMMessage(rdmMessage);
        await base.OnResponseMessage(rdmMessage);
    }

    /// <summary>A request packed into PACKED_PID_SUB or PACKED_PID_INDEX, answered as if it came by itself.</summary>
    internal RDMMessage ProcessPackedRequest(RDMMessage rdmMessage) => processRequestMessage(rdmMessage);

    /// <summary>
    /// The request answered with the strings restricted to ASCII in UTF-8, if the controller sets the Unicode flag and the device says it
    /// understands it (CONTROLLER_FLAG_SUPPORT, E1.20-2025); otherwise in ASCII, accents left out.
    /// </summary>
    protected RDMMessage processRequestMessage(RDMMessage rdmMessage)
    {
        // E1.20 9.2: the root answers for its sub-devices, the request goes to the addressed one
        if (rdmMessage is not null && this.Subdevice.IsRoot && rdmMessage.Command != ERDM_Command.DISCOVERY_COMMAND && rdmMessage.SubDevice != this.Subdevice)
            return routeToSubDevices(rdmMessage);
        return processOwnRequestMessage(rdmMessage, false);
    }

    /// <summary>
    /// A request to a sub-device of this root (E1.20 9.2.2):
    /// <list type="bullet">
    /// <item>a sub-device the root has answers it,</item>
    /// <item>an unknown sub-device is NACKed with SUB_DEVICE_OUT_OF_RANGE,</item>
    /// <item>SUB_DEVICE_ALL_CALL: a SET goes to every sub-device (not to the root), a GET is NACKed with SUB_DEVICE_OUT_OF_RANGE,
    /// as is any command if the device has no sub-devices; a SET that fails in some sub-devices is NR_ALL_CALL_SET_FAIL.</item>
    /// </list>
    /// A request to the broadcast UID is not answered.
    /// </summary>
    private RDMMessage routeToSubDevices(RDMMessage rdmMessage)
    {
        var subDevices = this.SubDevices?.OfType<AbstractGeneratedRDMDevice>().Where(sd => !ReferenceEquals(sd, this) && !sd.Subdevice.IsRoot).OrderBy(sd => sd.Subdevice.ID).ToList()
            ?? new List<AbstractGeneratedRDMDevice>();

        if (!rdmMessage.SubDevice.IsBroadcast)
        {
            var subDevice = subDevices.FirstOrDefault(sd => sd.Subdevice == rdmMessage.SubDevice);
            if (subDevice is not null)
                return subDevice.processOwnRequestMessage(rdmMessage, false);
            return finalizeResponse(rdmMessage, nack(rdmMessage, ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE), true);
        }

        if (rdmMessage.Command != ERDM_Command.SET_COMMAND || subDevices.Count == 0)
            return finalizeResponse(rdmMessage, nack(rdmMessage, ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE), true);

        var answers = new List<RDMMessage>();
        foreach (var subDevice in subDevices)
        {
            try
            {
                answers.Add(subDevice.processOwnRequestMessage(rdmMessage, true));
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex, $"SET {rdmMessage.Parameter} to all sub-devices of {UID} failed in {subDevice.Subdevice}");
                answers.Add(null);
            }
        }

        RDMMessage response;
        var nacks = answers.Where(a => a is null || a.ResponseType == ERDM_ResponseType.NACK_REASON).ToList();
        if (nacks.Count == 0)
            response = answers.First();
        else if (nacks.Count == answers.Count && nacks.All(n => n is not null) && nacks.Select(n => n.NackReason).Distinct().Count() == 1)
            response = nack(rdmMessage, nacks[0].NackReason.Value); // all refused it for the same reason, e.g. none supports the PID
        else
            response = nack(rdmMessage, ERDM_NackReason.NR_ALL_CALL_SET_FAIL);
        return finalizeResponse(rdmMessage, response, true);
    }

    private static RDMMessage nack(RDMMessage request, ERDM_NackReason reason)
        => new RDMMessage(reason) { Parameter = request.Parameter, Command = request.Command | ERDM_Command.RESPONSE };

    /// <summary>The response addressed back to the controller, with the sub-device of the request; <c>null</c> for a broadcast request.</summary>
    private RDMMessage finalizeResponse(RDMMessage request, RDMMessage response, bool answerAllCall)
    {
        if (request.SubDevice == SubDevice.Broadcast && !answerAllCall)
            return null;
        if (request.DestUID.IsBroadcast) // no Response on Broadcast
            return null;

        response ??= new RDMMessage(ERDM_NackReason.UNKNOWN_PID) { Parameter = request.Parameter, Command = request.Command | ERDM_Command.RESPONSE };

        response.TransactionCounter = request.TransactionCounter;
        response.SourceUID = request.DestUID;
        response.DestUID = request.SourceUID;
        response.SubDevice = request.SubDevice;
        if (response.ResponseType == ERDM_ResponseType.NACK_REASON)
            Logger?.LogTrace($"RDM NACK: {response.NackReason} for Parameter: {response.Parameter} on Device: {this.UID} with Subdevice: {response.SubDevice}");
        return response;
    }

    /// <param name="allCall">The request is part of a SET to all sub-devices: the answer is returned to the root, which answers for all.</param>
    private RDMMessage processOwnRequestMessage(RDMMessage rdmMessage, bool allCall)
    {
        bool unicode = rdmMessage?.ControllerFlags?.HasFlag(ERDM_ControllerFlags.Unicode) == true
            && _modules?.OfType<ControllerFlagSupportModule>().FirstOrDefault()?.Flags?.Unicode == true;
        using var unicodeScope = Metadata.JSON.OneOfTypes.StringType.UnicodeScope(unicode);
        return processRequestMessageInScope(rdmMessage, allCall);
    }
    private RDMMessage processRequestMessageInScope(RDMMessage rdmMessage, bool allCall)
    {
        RDMMessage response = null;
        try
        {
            var controllerCache = getControllerCommunicationCache(rdmMessage.SourceUID);
            controllerCache.Seen();
            // any other request ends an answer of several parts (E1.20 6.3.2); the messages not told so far are told with the next one
            if (rdmMessage.Parameter != ERDM_Parameter.QUEUED_MESSAGE || rdmMessage.Command != ERDM_Command.GET_COMMAND)
                controllerCache.StatusMessagesToContinue = null;
            if (rdmMessage.Command == ERDM_Command.DISCOVERY_COMMAND)
            {
                switch (rdmMessage.Parameter)
                {
                    case ERDM_Parameter.DISC_MUTE:
                        DiscoveryMuted = true;
                        response = new RDMMessage
                        {
                            Parameter = ERDM_Parameter.DISC_MUTE,
                            Command = ERDM_Command.DISCOVERY_COMMAND_RESPONSE,
                            SourceUID = UID,
                            DestUID = rdmMessage.SourceUID,
                            ParameterData = new DiscMuteUnmuteResponse().ToPayloadData()
                        };
                        return rdmMessage.DestUID != UID.Broadcast ? response : null;
                    case ERDM_Parameter.DISC_UN_MUTE:
                        DiscoveryMuted = false;
                        response = new RDMMessage
                        {
                            Parameter = ERDM_Parameter.DISC_UN_MUTE,
                            Command = ERDM_Command.DISCOVERY_COMMAND_RESPONSE,
                            SourceUID = UID,
                            DestUID = rdmMessage.SourceUID,
                            ParameterData = new DiscMuteUnmuteResponse().ToPayloadData()
                        };
                        return rdmMessage.DestUID != UID.Broadcast ? response : null;
                    case ERDM_Parameter.DISC_UNIQUE_BRANCH when rdmMessage.Value is DiscUniqueBranchRequest discUniqueBranchRequest:
                        if (UID >= discUniqueBranchRequest.StartUid && UID <= discUniqueBranchRequest.EndUid)
                        {
                            if (DiscoveryMuted)
                                return null;
                            response = new RDMMessage
                            {
                                Parameter = ERDM_Parameter.DISC_UNIQUE_BRANCH,
                                Command = ERDM_Command.DISCOVERY_COMMAND_RESPONSE,
                                SourceUID = UID,
                                DestUID = rdmMessage.SourceUID,
                            };
                            return response;
                        }
                        return null;
                }
            }

            // Parameter Data that does not fit the define is not interpreted (E1.20 Table A-17: NR_FORMAT_ERROR, NR_DATA_OUT_OF_RANGE),
            // a not supported parameter is still answered with NR_UNKNOWN_PID
            if ((rdmMessage.Command == ERDM_Command.GET_COMMAND || rdmMessage.Command == ERDM_Command.SET_COMMAND) && this.Parameters.Contains(rdmMessage.Parameter))
            {
                MetadataJSONObjectDefine define = null;
                try
                {
                    define = MetadataFactory.GetDefine(new ParameterBag(rdmMessage.Parameter, UID.ManufacturerID, DeviceInfo?.DeviceModelId, DeviceInfo?.SoftwareVersionId));
                }
                catch (DefineNotFoundException)
                {
                }
                var validation = MetadataFactory.ValidatePayload(define, Tools.ConvertCommandDublicateToCommand(rdmMessage.Command), rdmMessage.ParameterData, out string reason);
                if (validation != EPayloadValidation.Valid)
                {
                    Logger?.LogWarning($"{rdmMessage.Parameter} ({rdmMessage.Command}) of {rdmMessage.SourceUID} is rejected: {reason}");
                    response = new RDMMessage(validation == EPayloadValidation.InvalidBoolean ? ERDM_NackReason.DATA_OUT_OF_RANGE : ERDM_NackReason.FORMAT_ERROR)
                    {
                        Parameter = rdmMessage.Parameter,
                        Command = rdmMessage.Command | ERDM_Command.RESPONSE
                    };
                    goto FAIL;
                }
                if (define is not null)
                {
                    // E1.20 Table A-17: a GET of a SET only parameter (or the other way round) is NR_UNSUPPORTED_COMMAND_CLASS, nothing changes
                    if ((rdmMessage.Command == ERDM_Command.GET_COMMAND && !define.GetRequest.HasValue)
                        || (rdmMessage.Command == ERDM_Command.SET_COMMAND && !define.SetRequest.HasValue))
                    {
                        response = nack(rdmMessage, ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);
                        goto FAIL;
                    }
                    // the define says for which devices the command is allowed (root, sub-devices, all sub-devices), e.g. STATUS_MESSAGES
                    // only of the root, SUB_DEVICE_STATUS_REPORT_THRESHOLD only of sub-devices (E1.20 9.2.3, 10.3.5)
                    if (!isAllowedFor(rdmMessage.Command == ERDM_Command.GET_COMMAND ? define.GetRequestSubdeviceRange : define.SetRequestsSubdeviceRange, rdmMessage.SubDevice))
                    {
                        response = nack(rdmMessage, ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE);
                        goto FAIL;
                    }
                }
                if (rdmMessage.Command == ERDM_Command.SET_COMMAND)
                {
                    // E1.37-1 3.7: a module (e.g. the lock state) can forbid the SET of other parameters; its own parameters it decides itself
                    foreach (var protection in this.Modules.OfType<IWriteProtection>())
                    {
                        if (protection is IParameterIDModule own && own.SupportedParameters.Contains(rdmMessage.Parameter))
                            continue;
                        if (protection.IsWriteProtected(rdmMessage.Parameter))
                        {
                            response = nack(rdmMessage, ERDM_NackReason.WRITE_PROTECT);
                            goto FAIL;
                        }
                    }
                    // without a module the device itself stores the value: one outside the ranges of the define, or not one of its labels
                    // where only those are allowed, is NACKed and changes nothing (a module checks its values itself, with the NACK reason
                    // its standard asks for, e.g. NR_ENDPOINT_NUMBER_INVALID)
                    if (!this.Modules.OfType<IParameterIDModule>().Any(m => m.IsHandlingParameter(rdmMessage.Parameter, rdmMessage.Command))
                        && MetadataFactory.ValidatePayloadValues(define, Metadata.JSON.Command.ECommandDublicate.SetRequest, rdmMessage.ParameterData, out string valueReason) == EPayloadValidation.OutOfRange)
                    {
                        Logger?.LogWarning($"{rdmMessage.Parameter} ({rdmMessage.Command}) of {rdmMessage.SourceUID} is rejected: {valueReason}");
                        response = nack(rdmMessage, ERDM_NackReason.DATA_OUT_OF_RANGE);
                        goto FAIL;
                    }
                }
            }

            var module = this.Modules.OfType<IParameterIDModule>().FirstOrDefault(m => m.IsHandlingParameter(rdmMessage.Parameter, rdmMessage.Command));
            if (module is not null)
            {
                response = module.HandleRequest(rdmMessage);
                if (response != null)
                    goto FAIL;
            }

            if (rdmMessage.SubDevice != SubDevice.Broadcast && !(this.SubDevices?.Any(sd => sd.Subdevice == rdmMessage.SubDevice) ?? true))
            {
                response = new RDMMessage(ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                goto FAIL;
            }
            if (rdmMessage.Command == ERDM_Command.GET_COMMAND)
            {
                ERDM_Parameter parameter = rdmMessage.Parameter;
                object requestValue = rdmMessage.Value;
                byte messageCounter = 0;
                if (rdmMessage.SubDevice == SubDevice.Broadcast) // no Response on Broadcast Subdevice, because this can't work on a if there are more then one Device responding on a single line.
                {
                    response = new RDMMessage(ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE) { Parameter = parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                    goto FAIL;
                }
                // E1.20 6.3.2: the controller gets the rest of an ACK_OVERFLOW by repeating the same request; any other request ends it
                if (overflowCacheBags.TryGetValue(rdmMessage.SourceUID, out OverflowCacheBag overflowCache))
                {
                    if (!overflowCache.Timeouted && overflowCache.IsContinuedBy(rdmMessage) && overflowCache.Cache.TryDequeue(out byte[] overflowData))
                    {
                        response = new RDMMessage
                        {
                            Parameter = overflowCache.ResponseParameter,
                            Command = ERDM_Command.GET_COMMAND_RESPONSE,
                            ControllerFlags_or_MessageCounter = messageCounter,
                            ParameterData = overflowData,
                        };
                        if (!overflowCache.Cache.TryPeek(out _))
                            overflowCacheBags.TryRemove(rdmMessage.SourceUID, out _);
                        else
                            response.PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK_OVERFLOW;
                        goto FAIL;
                    }
                    overflowCacheBags.TryRemove(rdmMessage.SourceUID, out _);
                }
                if (parameter == ERDM_Parameter.QUEUED_MESSAGE)
                {
                    if (!SupportQueued)
                        goto FAIL;

                    ERDM_Status statusCode = ERDM_Status.NONE;
                    if (requestValue is ERDM_Status status)
                        statusCode = status;

                    if (statusCode == ERDM_Status.NONE)
                    {
                        response = new RDMMessage(ERDM_NackReason.FORMAT_ERROR) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                        goto FAIL;
                    }
                    else if (statusCode == ERDM_Status.GET_LAST_MESSAGE)
                    {
                        response = controllerCache.GetLastSendQueuedOrStatusRDMMessageResponse();
                        if (response != null)
                            goto FAIL;

                        response = new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                        goto FAIL;
                    }

                    // the next part of status messages comes before everything else that is queued: the controller puts the parts together
                    if (controllerCache.StatusMessagesToContinue == statusCode || controllerCache.ParameterUpdatedBag.IsEmpty)
                    {
                        response = new RDMMessage
                        {
                            Parameter = ERDM_Parameter.STATUS_MESSAGES,
                            Command = ERDM_Command.GET_COMMAND_RESPONSE,
                            ControllerFlags_or_MessageCounter = (byte)Math.Min(controllerCache.ParameterUpdatedBag.Count, byte.MaxValue)
                        };
                        if (statusMessageModule is not null)
                            fillRDMMessageWithStatusMessageData(controllerCache, statusCode, ref response);

                        goto FAIL;
                    }
                    else if (controllerCache.ParameterUpdatedBag.TryDequeue(out var item))
                    {
                        parameter = item.Parameter;
                        // queued status messages are answered with the status type the controller asked for
                        requestValue = item.Parameter == ERDM_Parameter.STATUS_MESSAGES ? statusCode : item.Index;
                        messageCounter = (byte)Math.Min(controllerCache.ParameterUpdatedBag.Count, byte.MaxValue);
                    }
                }
                if (parameter == ERDM_Parameter.STATUS_MESSAGES)
                {
                    ERDM_Status statusCode = ERDM_Status.NONE;
                    if (requestValue is ERDM_Status status)
                        statusCode = status;
                    if (statusMessageModule is not null)
                    {
                        if (statusCode == ERDM_Status.GET_LAST_MESSAGE)
                        {
                            response = controllerCache.GetLastSendQueuedOrStatusRDMMessageResponse();
                            if (response != null)
                                goto FAIL;

                            response = new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                            goto FAIL;
                        }
                        else
                        {
                            response = new RDMMessage
                            {
                                Parameter = ERDM_Parameter.STATUS_MESSAGES,
                                Command = ERDM_Command.GET_COMMAND_RESPONSE,
                                ControllerFlags_or_MessageCounter = 0,
                                PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK
                            };

                            fillRDMMessageWithStatusMessageData(controllerCache, statusCode, ref response);
                            controllerCache.SetLastSendQueuedOrStatusRDMMessageResponse(response);
                            controllerCache.SetLastSendRDMMessageResponse(response);
                            goto FAIL;
                        }
                    }
                    else goto FAIL;
                }
                else
                    removeParameterFromParameterUpdateBag(parameter, requestValue);

                parameterValues.TryGetValue(parameter, out object responseValue);

                // without a value there is nothing to send: a parameter the device does not have is UNKNOWN_PID, an entry of an
                // indexed parameter it does not have (e.g. the description of a PID it does not describe) is DATA_OUT_OF_RANGE
                if (responseValue is null && !this.Parameters.Contains(parameter))
                {
                    response = new RDMMessage(ERDM_NackReason.UNKNOWN_PID) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                    goto FAIL;
                }
                if ((responseValue is null && requestValue is not null)
                    || (responseValue is ConcurrentDictionary<object, object> indexed && (requestValue is null || !indexed.TryGetValue(requestValue, out var entry) || entry is null)))
                {
                    response = new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                    goto FAIL;
                }

                var parameterBag = new ParameterBag(parameter, UID.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
                var define = MetadataFactory.GetDefine(parameterBag);
                if (define.GetRequest is null)
                {
                    response = new RDMMessage(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                    goto FAIL;
                }
                var dataTreeBranch = DataTreeBranch.FromObject(responseValue, requestValue, parameterBag, ERDM_Command.GET_COMMAND_RESPONSE);
                try
                {
                    if (!dataTreeBranch.IsUnset)
                    {
                        var data = MetadataFactory.GetResponseMessageData(parameterBag, dataTreeBranch);
                        if (data != null)
                        {
                            byte[] pData = null;
                            if (data.Count() != 1)
                            {
                                var bag = new OverflowCacheBag(rdmMessage, parameter, data.ToList());
                                bag.Cache.TryDequeue(out pData);
                                overflowCacheBags[rdmMessage.SourceUID] = bag;
                            }
                            response = new RDMMessage
                            {
                                Parameter = parameter,
                                Command = ERDM_Command.GET_COMMAND_RESPONSE,
                                ControllerFlags_or_MessageCounter = messageCounter,
                                ParameterData = pData ?? data.FirstOrDefault() ?? new byte[0],
                                PortID_or_Responsetype = pData is null ? (byte)ERDM_ResponseType.ACK : (byte)ERDM_ResponseType.ACK_OVERFLOW
                            };
                        }
                        if (rdmMessage.Parameter == ERDM_Parameter.QUEUED_MESSAGE)
                            controllerCache.SetLastSendQueuedOrStatusRDMMessageResponse(response);
                        controllerCache.SetLastSendRDMMessageResponse(response);
                    }
                    else
                        goto FAIL;
                }
                catch (Exception e)
                {
                    Logger?.LogError(e, $"ParameterBag:{parameterBag}{Environment.NewLine}Command: {rdmMessage.Command}{Environment.NewLine}RequestValue: {requestValue ?? "<NULL>"}{Environment.NewLine}ResponseValue: {responseValue ?? "<NULL>"}");
                    // A parameter the device does not support has no value and ends here as well: that is UNKNOWN_PID.
                    // For a parameter the device has, the value it holds can not be turned into the response of its own define:
                    // a fault of the device, not of the request. UNKNOWN_PID would tell the controller that the parameter is not
                    // supported (and it stops asking for it).
                    response = new RDMMessage(this.Parameters.Contains(parameter) ? ERDM_NackReason.HARDWARE_FAULT : ERDM_NackReason.UNKNOWN_PID) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                    goto FAIL;
                }
            }
            else if (rdmMessage.Command == ERDM_Command.SET_COMMAND)
            {
                bool success = false;
                //Handle set Request
                if (parameterValues.TryGetValue(rdmMessage.Parameter, out object comparisonValue))
                {
                    success = true;
                    object responseValue = rdmMessage.Value;
                    // an indexed parameter keeps its entries: the SET addresses one of them, it does not replace the whole parameter
                    bool store = comparisonValue is not ConcurrentDictionary<object, object>;
                    if (comparisonValue is ConcurrentDictionary<object, object> dict)
                    {
                        switch (rdmMessage.Parameter)
                        {
                            case ERDM_Parameter.SENSOR_VALUE:
                                // E1.20 10.7.2: reset the sensor (0xFF: all); an unknown sensor is a NACK and nothing is reset
                                if (rdmMessage.Value is not byte sensorId)
                                {
                                    response = nack(rdmMessage, ERDM_NackReason.FORMAT_ERROR);
                                    goto FAIL;
                                }
                                var sensors = this.Sensors;
                                if (sensorId == byte.MaxValue)
                                {
                                    foreach (var sensor in sensors?.Values ?? Enumerable.Empty<Sensor>())
                                        sensor.ResetValues();
                                    // the answer to SENSOR_ALL_CALL is the sensor number and 0 for all values
                                    responseValue = new RDMSensorValue(0xff);
                                }
                                else if (sensors is not null && sensors.TryGetValue(sensorId, out Sensor resetSensor))
                                {
                                    resetSensor.ResetValues();
                                    responseValue = (RDMSensorValue)resetSensor;
                                }
                                else
                                {
                                    response = nack(rdmMessage, ERDM_NackReason.DATA_OUT_OF_RANGE);
                                    goto FAIL;
                                }
                                break;
                            default:
                                if (rdmMessage.Value is null || !dict.TryGetValue(rdmMessage.Value, out responseValue))
                                {
                                    response = nack(rdmMessage, ERDM_NackReason.DATA_OUT_OF_RANGE);
                                    goto FAIL;
                                }
                                break;
                        }
                    }

                    try
                    {
                        var parameterBag = new ParameterBag(rdmMessage.Parameter, UID.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
                        var dataTreeBranch = DataTreeBranch.FromObject(responseValue, rdmMessage.Value, parameterBag, ERDM_Command.SET_COMMAND_RESPONSE);
                        if (!dataTreeBranch.IsUnset)
                        {
                            var data = MetadataFactory.SetResponseMessageData(parameterBag, dataTreeBranch);
                            if (data != null)
                                response = new RDMMessage
                                {
                                    Parameter = rdmMessage.Parameter,
                                    Command = ERDM_Command.SET_COMMAND_RESPONSE,
                                    ParameterData = data.First(),
                                };
                        }
                        else
                            goto FAIL;
                    }
                    catch (Exception e)
                    {
                        Logger?.LogError(e);
                        if (e is ArgumentOutOfRangeException || e is KeyNotFoundException)
                            response = new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                        else
                            response = new RDMMessage(ERDM_NackReason.FORMAT_ERROR) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };

                        goto FAIL;
                    }

                    // the value is stored only once the request is valid and the answer is built
                    if (store && response is not null && response.ResponseType == ERDM_ResponseType.ACK)
                    {
                        bool valueAdded = false;
                        object oldValue = null;
                        parameterValues.AddOrUpdate(rdmMessage.Parameter, (_) =>
                        {
                            valueAdded = true;
                            return rdmMessage.Value;
                        }, (_, old) =>
                        {
                            valueAdded = false;
                            oldValue = old;
                            return rdmMessage.Value;
                        });
                        // raise the events after the value is stored, so handlers already read the new value
                        if (valueAdded)
                            InvokeParameterValueAdded(new ParameterValueAddedEventArgs(rdmMessage.Parameter, rdmMessage.Value));
                        else
                            InvokeParameterValueChanged(new ParameterValueChangedEventArgs(rdmMessage.Parameter, rdmMessage.Value, oldValue));
                    }
                }
                else if (Parameters.Contains(rdmMessage.Parameter))//Parameter is not in parameterValues
                {
                    var parameterBag = new ParameterBag(rdmMessage.Parameter, UID.ManufacturerID, DeviceInfo.DeviceModelId, DeviceInfo.SoftwareVersionId);
                    var define = MetadataFactory.GetDefine(parameterBag);
                    switch (rdmMessage.Parameter)
                    {
                        //case ERDM_Parameter.RECORD_SENSORS when rdmMessage.Value is byte sensorID:
                        //    success = true;
                        //    if (sensorID == 0xFF)//Broadcast
                        //        foreach (var sensor in Sensors.Values)
                        //            sensor.RecordValue();
                        //    else
                        //        Sensors[sensorID].RecordValue();
                        //    response = new RDMMessage
                        //    {
                        //        Parameter = rdmMessage.Parameter,
                        //        Command = ERDM_Command.SET_COMMAND_RESPONSE
                        //    };
                        //    goto FAIL;
                        //case ERDM_Parameter.CLEAR_STATUS_ID:
                        //    this.statusMessages.Clear();
                        //    setParameterValue(ERDM_Parameter.STATUS_MESSAGES, this.statusMessages.Select(sm => sm.Value).ToArray());
                        //    response = new RDMMessage
                        //    {
                        //        Parameter = rdmMessage.Parameter,
                        //        Command = ERDM_Command.SET_COMMAND_RESPONSE
                        //    };
                        //    goto FAIL;

                        default:
                            response = new RDMMessage(ERDM_NackReason.FORMAT_ERROR) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                            goto FAIL;
                    }
                }
                else
                    goto FAIL;

                //Do set Response
                if (!success)
                {
                    response = new RDMMessage(ERDM_NackReason.FORMAT_ERROR) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                    goto FAIL;
                }
            }
        }
        catch (Exception e)
        {
            Logger?.LogError(e, string.Empty);

            if (e is ArgumentOutOfRangeException || e is KeyNotFoundException)
                response = new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
            else
            {
                var define = MetadataFactory.GetDefine(new ParameterBag(rdmMessage.Parameter, (ushort)ManufacturerID, DeviceModelID, SoftwareVersionID));
                if (
                    (rdmMessage.Command == ERDM_Command.GET_COMMAND && !define.GetRequest.HasValue) ||
                    (rdmMessage.Command == ERDM_Command.SET_COMMAND && !define.SetRequest.HasValue))
                    response = new RDMMessage(ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
                else
                    response = new RDMMessage(ERDM_NackReason.FORMAT_ERROR) { Parameter = rdmMessage.Parameter, Command = rdmMessage.Command | ERDM_Command.RESPONSE };
            }
            goto FAIL;
        }
    FAIL:
        // a request to all sub-devices is answered by the root for all of them (see routeToSubDevices)
        return finalizeResponse(rdmMessage, response, allCall);
    }

    /// <summary>Whether the sub-device ranges of a define allow a command addressed to <paramref name="subDevice"/>; no ranges: all.</summary>
    private static bool isAllowedFor(Metadata.JSON.SubdevicesForRequests[] ranges, SubDevice subDevice)
    {
        if (ranges is null || ranges.Length == 0)
            return true;
        foreach (var range in ranges)
        {
            if (range.EnumValue is Metadata.JSON.SubdevicesForRequests.ESubdevicesForRequests kind)
            {
                if (kind == Metadata.JSON.SubdevicesForRequests.ESubdevicesForRequests.Root && subDevice.IsRoot)
                    return true;
                if (kind == Metadata.JSON.SubdevicesForRequests.ESubdevicesForRequests.Broadcast && subDevice.IsBroadcast)
                    return true;
                if (kind == Metadata.JSON.SubdevicesForRequests.ESubdevicesForRequests.Subdevices && !subDevice.IsRoot && !subDevice.IsBroadcast)
                    return true;
            }
            else if (range.ObjectValue is Metadata.JSON.SubdeviceType type)
            {
                if (type.Value is ushort value && value == subDevice.ID)
                    return true;
                if (type.Range is Metadata.JSON.SubdeviceRange r && subDevice.ID >= r.Minimum && subDevice.ID <= r.Maximum)
                    return true;
            }
        }
        return false;
    }

    public sealed override IReadOnlyDictionary<ERDM_Parameter, object> GetAllParameterValues()
    {
        return base.GetAllParameterValues();
    }

    private void updateParameterBag(ERDM_Parameter parameter, object index = null)
    {
        if (!IsInitialized || !_initialized)
            return;
        // a device that tells which sensors it reports (QUEUED_MESSAGE_SENSOR_SUBSCRIBE) queues only their values; the others are polled
        if (parameter == ERDM_Parameter.SENSOR_VALUE && index is byte sensor
            && _modules.OfType<QueuedMessageSensorSubscribeModule>().FirstOrDefault() is QueuedMessageSensorSubscribeModule subscribe
            && !subscribe.IsSubscribed(sensor))
            return;
        try
        {
            addOrUpdateParameterFromParameterUpdateBag(parameter, index);
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
    }
    private void addOrUpdateParameterFromParameterUpdateBag(ERDM_Parameter parameter, object index = null)
    {
        foreach (var cache in controllerCommunicationCache)
        {
            if (cache.Value.ParameterUpdatedBag.Any(p => p.Parameter == parameter))
            {
                var tempQueue = new ConcurrentQueue<ParameterUpdatedBag>();
                while (cache.Value.ParameterUpdatedBag.TryDequeue(out var item))
                    if (!(item.Parameter.Equals(parameter) && Equals(item.Index, index)))
                        tempQueue.Enqueue(item);


                while (tempQueue.TryDequeue(out var item))
                    cache.Value.ParameterUpdatedBag.Enqueue(item);
            }
            cache.Value.ParameterUpdatedBag.Enqueue(new ParameterUpdatedBag(parameter, index));
        }
    }
    /// <summary>
    /// Removes the queued updates a direct GET already answered: the ones of <paramref name="parameter"/> without an index,
    /// and of an indexed parameter the one of <paramref name="index"/> (the index is boxed: compared by value).
    /// </summary>
    private void removeParameterFromParameterUpdateBag(ERDM_Parameter parameter, object index = null)
    {
        bool answered(ParameterUpdatedBag p) => p.Parameter == parameter && (p.Index is null || Equals(p.Index, index));
        foreach (var cache in controllerCommunicationCache)
        {
            if (cache.Value.ParameterUpdatedBag.Any(answered))
            {
                var tempQueue = new ConcurrentQueue<ParameterUpdatedBag>();
                while (cache.Value.ParameterUpdatedBag.TryDequeue(out var item))
                    if (!answered(item))
                        tempQueue.Enqueue(item);


                while (tempQueue.TryDequeue(out var item))
                    cache.Value.ParameterUpdatedBag.Enqueue(item);
            }
        }
    }


    /// <summary>
    /// E1.20 10.3.2: the status messages of the requested type and above that this controller did not get yet, at most 25 at once
    /// (ACK_OVERFLOW when more are waiting). STATUS_NONE returns none. The root also reports the messages of its sub-devices, each sub-device
    /// only from its SUB_DEVICE_STATUS_REPORT_THRESHOLD on (10.3.5). A delivered message is not sent again, unless it changes (e.g. cleared).
    /// </summary>
    private void fillRDMMessageWithStatusMessageData(ControllerCommunicationCache controllerCache, ERDM_Status statusCode, ref RDMMessage rdmMessage)
    {
        controllerCache.StatusMessagesToContinue = null;
        if (statusCode == ERDM_Status.NONE)
            return;

        var pending = collectStatusMessages()
            .Where(m => matchStausCode(statusCode, m.Message) && !controllerCache.IsStatusMessageDelivered(m.SubDevice, m.Key, m.Message))
            .ToList();
        if (pending.Count == 0)
            return;

        var sent = pending.Take(25).ToList();
        List<byte> data = new List<byte>();
        foreach (var m in sent)
        {
            data.AddRange(m.Message.ToPayloadData());
            controllerCache.SetStatusMessageDelivered(m.SubDevice, m.Key, m.Message);
        }
        if (pending.Count > sent.Count)
        {
            rdmMessage.PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK_OVERFLOW;
            controllerCache.StatusMessagesToContinue = statusCode;
        }
        rdmMessage.ParameterData = data.ToArray();

        static bool matchStausCode(ERDM_Status statusCode, RDMStatusMessage statusMessage)
        {
            if (statusCode == ERDM_Status.GET_LAST_MESSAGE)
                throw new NotSupportedException($"The StatusCode: {statusCode}, not supported in this Method.");

            if (statusMessage.EStatusType == ERDM_Status.GET_LAST_MESSAGE)
                throw new NotSupportedException($"The StatusCode: {statusMessage.EStatusType}, not supported in this Method.");

            var statusType = statusMessage.EStatusType & ~ERDM_Status.CLEARED;

            return statusType >= statusCode;
        }
    }

    /// <summary>The status messages of this device and, for the root, of its sub-devices (from their report threshold on).</summary>
    private IEnumerable<(ushort SubDevice, int Key, RDMStatusMessage Message)> collectStatusMessages()
    {
        var devices = new List<AbstractGeneratedRDMDevice> { this };
        if (this.Subdevice.IsRoot && this.SubDevices is not null)
            devices.AddRange(this.SubDevices.OfType<AbstractGeneratedRDMDevice>().Where(sd => !ReferenceEquals(sd, this) && !sd.Subdevice.IsRoot).OrderBy(sd => sd.Subdevice.ID));
        foreach (var device in devices)
        {
            var messages = device.StatusMessages;
            if (messages is null)
                continue;
            var threshold = device.Subdevice.IsRoot ? null : device.Modules.OfType<SubDeviceStatusReportThresholdModule>().FirstOrDefault();
            // messages can be added meanwhile: sorting the dictionary itself fails then (it copies as many as there were before)
            var snapshot = new List<KeyValuePair<int, RDMStatusMessage>>();
            foreach (var pair in messages)
                snapshot.Add(pair);
            foreach (var pair in snapshot.OrderBy(p => p.Key))
            {
                if (pair.Value is null || pair.Value.EStatusType == ERDM_Status.GET_LAST_MESSAGE)
                    continue;
                if (threshold is not null && !threshold.Reports(pair.Value.EStatusType))
                    continue;
                yield return (device.Subdevice.ID, pair.Key, pair.Value);
            }
        }
    }
    private ControllerCommunicationCache getControllerCommunicationCache(UID uid)
    {
        if (!controllerCommunicationCache.TryGetValue(uid, out var cache))
        {
            cache = new ControllerCommunicationCache(uid);
            controllerCommunicationCache.TryAdd(uid, cache);
        }
        return cache;
    }
    protected sealed override void OnDispose()
    {
        RDMSharp.Instance.RequestReceivedEvent -= Instance_RequestReceivedEvent;
        foreach (var module in _modules.OfType<IDisposable>())
        {
            try
            {
                module.Dispose();
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
            }
        }
        try
        {
            onDispose();
        }
        catch (Exception e)
        {
            Logger?.LogError(e);
        }
    }
    protected abstract void onDispose();

    private class OverflowCacheBag
    {
        public readonly ERDM_Parameter Parameter;
        public readonly ERDM_Parameter ResponseParameter;
        public readonly SubDevice SubDevice;
        public readonly ERDM_Command Command;
        private readonly byte[] requestData;
        public readonly DateTime CreationTime;
        public readonly Queue<byte[]> Cache = new Queue<byte[]>();

        public OverflowCacheBag(RDMMessage request, ERDM_Parameter responseParameter, IReadOnlyCollection<byte[]> cache) : this(request.Parameter, cache)
        {
            ResponseParameter = responseParameter;
            SubDevice = request.SubDevice;
            Command = request.Command;
            requestData = request.ParameterData ?? Array.Empty<byte>();
        }

        /// <summary>The request is the one that started the overflow again (same PID, sub-device, command and data).</summary>
        public bool IsContinuedBy(RDMMessage request)
            => request.Parameter == Parameter && request.SubDevice == SubDevice && request.Command == Command
                && (request.ParameterData ?? Array.Empty<byte>()).AsSpan().SequenceEqual(requestData);

        public bool Timeouted
        {
            get
            {
                return (DateTime.UtcNow - CreationTime).TotalSeconds > 5;
            }
        }

        public OverflowCacheBag(ERDM_Parameter parameter, IReadOnlyCollection<byte[]> cache)
        {
            Parameter = parameter;
            ResponseParameter = parameter;
            CreationTime = DateTime.UtcNow;
            foreach (var c in cache)
                Cache.Enqueue(c);
        }
    }

    private class ControllerCommunicationCache
    {
        public readonly UID Uid;
        public DateTime LastSeen = DateTime.UtcNow;
        private ConcurrentDictionary<ERDM_Status, int> lastSendStatusMessageID;
        private RDMMessage lastSendQueuedOrStatusRDMMessageResponse;
        private RDMMessage lastSendRDMMessageResponse;

        internal ConcurrentQueue<ParameterUpdatedBag> ParameterUpdatedBag = new ConcurrentQueue<ParameterUpdatedBag>();

        /// <summary>The last answer was a part of the status messages from this type on, more follow (ACK_OVERFLOW); otherwise null.</summary>
        internal ERDM_Status? StatusMessagesToContinue;

        public ControllerCommunicationCache(UID uid)
        {
            this.Uid = uid;
        }
        public void Seen()
        {
            LastSeen = DateTime.UtcNow;
        }

        public int GetLastSendStatusMessageID(ERDM_Status statusCode)
        {
            if (lastSendStatusMessageID?.TryGetValue(statusCode, out int id) ?? false)
                return id;

            return -1;
        }

        public void SetLastSendStatusMessageID(ERDM_Status statusCode, int id)
        {
            lastSendStatusMessageID ??= new ConcurrentDictionary<ERDM_Status, int>();

            lastSendStatusMessageID.AddOrUpdate(statusCode, id, (o, p) => id);
        }
        /// <summary>
        /// What each status message was when it was sent to this controller, per sub-device and key: a message that changes (e.g. cleared)
        /// or a new message under a key used before is sent again.
        /// </summary>
        private readonly ConcurrentDictionary<(ushort SubDevice, int Key), (ERDM_Status Type, ushort Id, short Value1, short Value2)> deliveredStatusMessages = new();

        private static (ERDM_Status, ushort, short, short) fingerprint(RDMStatusMessage message)
            => (message.EStatusType, message.StatusMessage, message.DataValue1, message.DataValue2);

        public bool IsStatusMessageDelivered(ushort subDevice, int key, RDMStatusMessage message)
            => deliveredStatusMessages.TryGetValue((subDevice, key), out var delivered) && delivered == fingerprint(message);

        public void SetStatusMessageDelivered(ushort subDevice, int key, RDMStatusMessage message)
            => deliveredStatusMessages[(subDevice, key)] = fingerprint(message);

        public void SetLastSendQueuedOrStatusRDMMessageResponse(RDMMessage rdmMessage)
        {
            lastSendQueuedOrStatusRDMMessageResponse = rdmMessage;
        }
        public RDMMessage GetLastSendQueuedOrStatusRDMMessageResponse()
        {
            return lastSendQueuedOrStatusRDMMessageResponse;
        }
        public void SetLastSendRDMMessageResponse(RDMMessage rdmMessage)
        {
            lastSendRDMMessageResponse = rdmMessage;
        }
        public RDMMessage GetLastSendRDMMessageResponse()
        {
            return lastSendRDMMessageResponse;
        }
    }
}