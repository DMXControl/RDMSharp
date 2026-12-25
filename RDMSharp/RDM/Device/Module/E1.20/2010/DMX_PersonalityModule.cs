using Microsoft.Extensions.Logging;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class DMX_PersonalityModule : AbstractParameterIDModule
{
    private const string _moduleName = "DMX_Personality";
    private const string _moduleDisplayName = "DMX Personality";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.DMX_PERSONALITY,
        ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION
    };

    public override string DisplayName => _moduleDisplayName;

    private IPersonality currentPersonality;
    public IPersonality CurrentPersonality
    {
        get
        {
            return currentPersonality;
            //if (ParentGeneratedDevice is not null)
            //    return _generatedPersonalities?.FirstOrDefault(p => p.ID == CurrentPersonalityId);

            //else if (ParentRemoteDevice is not null)
            //    return ParentRemoteDevice.PersonalityModel.Personality;
            //return null;
        }
        private set
        {
            if (currentPersonality == value)
                return;
            currentPersonality = value;
            if (ParentGeneratedDevice is not null && value is not null)
                ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DMX_PERSONALITY, new RDMDMXPersonality(value.ID, PersonalitiesCount));
            OnPropertyChanged();
        }
    }
    private byte _initialPersonalityId;

    public bool IsSettable
    {
        get
        {
            return field;
        }
        private set
        {
            if (field == value)
                return;
            field = value;
            OnPropertyChanged();
        }
    }
    public bool IsUsable
    {
        get
        {
            return field;
        }
        private set
        {
            if (field == value)
                return;
            field = value;
            OnPropertyChanged();
        }
    }

    //public byte? CurrentPersonalityId
    //{
    //    get
    //    {
    //        if (ParentDevice is null)
    //            return _currentPersonalityId;
    //        object res;
    //        if (ParentDevice.TryGetParameterValue(ERDM_Parameter.DMX_PERSONALITY, out res))
    //            if (res is RDMDMXPersonality personality)
    //                return personality.CurrentPersonality;
    //        return _currentPersonalityId;
    //    }
    //    set
    //    {
    //        if (!value.HasValue)
    //            throw new NullReferenceException($"{CurrentPersonalityId} can't be null if {ERDM_Parameter.DMX_PERSONALITY} is Supported");
    //        if (value.Value == 0)
    //            throw new ArgumentOutOfRangeException($"{CurrentPersonalityId} can't 0 if {ERDM_Parameter.DMX_PERSONALITY} is Supported");


    //        _currentPersonalityId = value.Value;
    //        if (ParentGeneratedDevice is not null)
    //        {
    //            if (!this._generatedPersonalities.Any(p => p.ID == value.Value))
    //                throw new ArgumentOutOfRangeException($"No Personality found with ID: {value.Value}");
    //            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DMX_PERSONALITY, new RDMDMXPersonality(value.Value, PersonalitiesCount));
    //        }
    //        if (ParentRemoteDevice is not null)
    //        {
    //            if (!this.PersonalityDesriptions.Any(p => p.PersonalityId == value.Value))
    //                throw new ArgumentOutOfRangeException($"No Personality found with ID: {value.Value}");
    //            _ = ParentRemoteDevice.SetParameter(ERDM_Parameter.DMX_PERSONALITY, value);
    //        }
    //    }
    //}
    /// <summary>
    /// The DMX_PERSONALITY value of the device (current personality and count), <c>null</c> until it answered.
    /// Without it (e.g. a device that does not list DMX_PERSONALITY, its support is assumed from DEVICE_INFO) the values of DEVICE_INFO.
    /// </summary>
    public RDMDMXPersonality DmxPersonality
    {
        get
        {
            if (ParentDevice is null)
                return null;
            if (ParentDevice.TryGetParameterValue(ERDM_Parameter.DMX_PERSONALITY, out object res) && res is RDMDMXPersonality personality)
                return personality;
            if (ParentDevice.DeviceInfo is RDMDeviceInfo info && info.Dmx512CurrentPersonality is byte current && current != 0 && info.Dmx512NumberOfPersonalities != 0)
                return new RDMDMXPersonality(current, info.Dmx512NumberOfPersonalities);
            return null;
        }
    }
    /// <summary>The ID of the current personality as the device reports it (the personality model may still load).</summary>
    public byte? CurrentPersonalityId => DmxPersonality?.CurrentPersonality ?? currentPersonality?.ID;
    /// <summary>How many personalities the device has: DMX_PERSONALITY, else the known descriptions.</summary>
    public byte PersonalityCount => DmxPersonality?.OfPersonalities is byte count && count != 0 ? count : (byte)PersonalityDesriptions.Count;

    public IReadOnlyCollection<RDMDMXPersonalityDescription> PersonalityDesriptions
    {
        get
        {
            if (ParentDevice is null)
                return Array.Empty<RDMDMXPersonalityDescription>();
            if (ParentDevice.TryGetParameterValue(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, out object res))
                if (res is ConcurrentDictionary<object, object> dict)
                    return dict.Select(d => d.Value).OfType<RDMDMXPersonalityDescription>().ToList().AsReadOnly();
            return Array.Empty<RDMDMXPersonalityDescription>();
        }
    }
    public readonly IReadOnlyCollection<GeneratedPersonality> _generatedPersonalities = null;
    public IReadOnlyCollection<IPersonality> Personalities
    {
        get
        {
            if (_generatedPersonalities is not null)
                return _generatedPersonalities;

            var known = ParentRemoteDevice?.DeviceModel?.KnownPersonalityModels;
            if (known is null)
                return Array.Empty<IPersonality>();
            return known.Select(pm => pm.Personality).Where(p => p is not null).ToList().AsReadOnly();
        }
    }
    public readonly byte PersonalitiesCount;
    //private ushort currentPersonalityFootprint;
    //public ushort CurrentPersonalityFootprint
    //{
    //    get
    //    {
    //        return currentPersonalityFootprint;
    //    }
    //    private set
    //    {
    //        if (currentPersonalityFootprint == value)
    //            return;
    //        currentPersonalityFootprint = value;
    //        OnPropertyChanged();
    //    }
    //}

    public DMX_PersonalityModule(byte initialPersonalityId, params GeneratedPersonality[] personalities) : base(
        _moduleName,
        _moduleParameters)
    {
        if (personalities is null || personalities.Length == 0)
            throw new ArgumentException("At least one personality is needed.", nameof(personalities));
        if (personalities.Any(p => p is null))
            throw new ArgumentException("A personality is null.", nameof(personalities));
        // E1.20 10.6.1: the personalities are numbered one after the other from 1
        var ids = personalities.Select(p => (int)p.ID).OrderBy(id => id).ToArray();
        for (int i = 0; i < ids.Length; i++)
            if (ids[i] != i + 1)
                throw new ArgumentException($"The personalities have to be numbered 1 to {ids.Length} without gaps or doubles, found: {string.Join(", ", ids)}", nameof(personalities));
        if (!personalities.Any(p => p.ID == initialPersonalityId))
            throw new ArgumentOutOfRangeException($"No Personality found with ID: {initialPersonalityId}");

        _initialPersonalityId = initialPersonalityId;
        _generatedPersonalities = personalities.OrderBy(p => p.ID).ToList().AsReadOnly();
        PersonalitiesCount = (byte)_generatedPersonalities.Count;

    }
    public DMX_PersonalityModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
        CurrentPersonality = ParentRemoteDevice.PersonalityModel?.Personality;
        //currentPersonalityFootprint = ParentRemoteDevice.PersonalityModel.SlotCount;
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        if (_generatedPersonalities is not null)
        {
            if (_generatedPersonalities.Count >= byte.MaxValue)
                throw new ArgumentOutOfRangeException($"There to many {_generatedPersonalities}! Maximum is {byte.MaxValue - 1}");

            if (_generatedPersonalities.Count != 0)
            {
                var persDesc = new ConcurrentDictionary<object, object>();
                foreach (var gPers in _generatedPersonalities)
                    if (!persDesc.TryAdd(gPers.ID, new RDMDMXPersonalityDescription(gPers)))
                        throw new Exception($"{gPers.ID} already used as {nameof(gPers.ID)}");

                device.setParameterValue(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, persDesc);
            }
        }
        // the initial personality is known to exist (checked in the constructor), no need to wait for anything
        CurrentPersonality = _generatedPersonalities?.FirstOrDefault(p => p.ID == _initialPersonalityId);
    }
    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        // the work can wait for the device; an exception (also of a PropertyChanged subscriber) is logged, not thrown into the device
        RunSafe(() => parameterChanged(parameter, newValue));
    }
    private async Task parameterChanged(ERDM_Parameter parameter, object newValue)
    {
        try
        {
            switch (parameter)
            {
                case ERDM_Parameter.DMX_PERSONALITY:
                    updateUsability();
                    OnPropertyChanged(nameof(DmxPersonality));
                    OnPropertyChanged(nameof(CurrentPersonalityId));
                    OnPropertyChanged(nameof(PersonalityCount));
                    if (newValue is RDMDMXPersonality personality)
                    {
                        if (ParentGeneratedDevice is not null)
                            await SetPersonality(personality.CurrentPersonality);

                        else if (ParentRemoteDevice is not null)
                        {
                            try
                            {
                                var model = ParentRemoteDevice.DeviceModel;
                                if (model is null)
                                    return;
                                var pm = model.KnownPersonalityModels?.FirstOrDefault(p => p.Personality?.ID == personality.CurrentPersonality);
                                if (pm is null)
                                    pm = model.getPersonalityModel(ParentRemoteDevice, personality.CurrentPersonality);
                                if (pm is null)
                                    return;
                                if (!pm.IsInitialized)
                                    await pm.Initialize();
                                // a later change may have come while the model was read: the older personality must not replace it
                                if (DmxPersonality?.CurrentPersonality != personality.CurrentPersonality)
                                    return;
                                CurrentPersonality = pm.Personality;
                            }
                            catch (Exception ex)
                            {
                                Logger?.LogError(ex);
                            }
                        }
                    }
                    break;
                case ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION:
                    updateUsability();
                    OnPropertyChanged(nameof(PersonalityDesriptions));
                    OnPropertyChanged(nameof(PersonalityCount));
                    OnPropertyChanged(nameof(Personalities));
                    break;
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, $"Error in {nameof(DMX_PersonalityModule)}.{nameof(ParameterChanged)} for {parameter}");
        }
    }
    /// <summary>Usable with one personality at least, settable with more than one (DMX_PERSONALITY or the descriptions).</summary>
    private void updateUsability()
    {
        int count = Math.Max(PersonalityCount, PersonalityDesriptions.Count);
        if (count > 0)
            IsUsable = true;
        if (count > 1)
            IsSettable = true;
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.DMX_PERSONALITY)
            return command == ERDM_Command.SET_COMMAND;
        return base.IsHandlingParameter(parameter, command);
    }
    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.DMX_PERSONALITY)
            if (message.Command == ERDM_Command.SET_COMMAND)
            {
                if (message.Value is byte b)
                {
                    try
                    {
                        if (this._generatedPersonalities.FirstOrDefault(p => p.ID == b) is IPersonality pers)
                            CurrentPersonality = pers;
                        else
                        {
                            return new RDMMessage(ERDM_NackReason.DATA_OUT_OF_RANGE)
                            {
                                DestUID = message.SourceUID,
                                SourceUID = message.DestUID,
                                Parameter = message.Parameter,
                                Command = ERDM_Command.SET_COMMAND_RESPONSE
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger?.LogError(ex);
                        return new RDMMessage(ERDM_NackReason.HARDWARE_FAULT)
                        {
                            DestUID = message.SourceUID,
                            SourceUID = message.DestUID,
                            Parameter = message.Parameter,
                            Command = ERDM_Command.SET_COMMAND_RESPONSE
                        };
                    }
                    return new RDMMessage()
                    {
                        DestUID = message.SourceUID,
                        SourceUID = message.DestUID,
                        Parameter = message.Parameter,
                        Command = ERDM_Command.SET_COMMAND_RESPONSE,
                    };
                }
                return new RDMMessage(ERDM_NackReason.FORMAT_ERROR)
                {
                    DestUID = message.SourceUID,
                    SourceUID = message.DestUID,
                    Parameter = message.Parameter,
                    Command = ERDM_Command.SET_COMMAND_RESPONSE
                };
            }
        return base.handleRequest(message);
    }
    /// <summary>SET FACTORY_DEFAULTS (E1.20 10.5.6): the personality the device was built with.</summary>
    protected internal override void RestoreFactoryDefault()
    {
        if (ParentGeneratedDevice is null)
            return;
        if (_generatedPersonalities?.FirstOrDefault(p => p.ID == _initialPersonalityId) is IPersonality initial)
            CurrentPersonality = initial;
    }

    public async Task<bool> SetPersonality(byte personalityId)
    {
        if (ParentGeneratedDevice is not null)
        {
            if (this._generatedPersonalities.FirstOrDefault(p => p.ID == personalityId) is not IPersonality pers)
                throw new ArgumentOutOfRangeException($"No Personality found with ID: {personalityId}");
            CurrentPersonality = pers;
        }
        if (ParentRemoteDevice is not null)
        {
            bool known = this.PersonalityDesriptions.Count != 0
                ? this.PersonalityDesriptions.Any(p => p.PersonalityId == personalityId)
                : personalityId >= 1 && personalityId <= PersonalityCount;
            if (!known)
                throw new ArgumentOutOfRangeException($"No Personality found with ID: {personalityId}");
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.DMX_PERSONALITY, personalityId);
        }
        return true;
    }
}