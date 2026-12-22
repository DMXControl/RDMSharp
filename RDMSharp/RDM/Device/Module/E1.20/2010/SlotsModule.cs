using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace RDMSharp.RDM.Device.Module;

public sealed class SlotsModule : AbstractParameterIDModule
{
    private const string _moduleName = "Slots";
    private const string _moduleDisplayName = "Slots";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.SLOT_INFO,
        ERDM_Parameter.SLOT_DESCRIPTION,
        ERDM_Parameter.DEFAULT_SLOT_VALUE
    };

    public override string DisplayName => _moduleDisplayName;

    public IPersonality CurrentPersonality
    {
        get
        {
            if (ParentGeneratedDevice is not null)
                return dmxPersonalityModule?.CurrentPersonality;
            else if (ParentRemoteDevice is not null)
                return ParentRemoteDevice.PersonalityModel?.Personality;
            return null;
        }
    }

    public IReadOnlyDictionary<ushort, Slot> Slots
    {
        get
        {
            return CurrentPersonality?.Slots;
        }
    }

    private DMX_PersonalityModule dmxPersonalityModule;
    private RemotePersonality waitingFor;

    public SlotsModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    public SlotsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        // a device without personalities has no slots to describe
        dmxPersonalityModule = device.Modules.OfType<DMX_PersonalityModule>().FirstOrDefault();
        if (dmxPersonalityModule is not null)
            dmxPersonalityModule.PropertyChanged += DmxPersonalityModule_PropertyChanged;
        updateParameterValues();
    }
    protected override void OnRemoteParentDeviceChanged(AbstractRemoteRDMDevice device)
    {
        device.PropertyChanged += DmxPersonalityModule_PropertyChanged;
    }

    protected override void OnDispose()
    {
        if (dmxPersonalityModule is not null)
            dmxPersonalityModule.PropertyChanged -= DmxPersonalityModule_PropertyChanged;
        if (ParentRemoteDevice is not null)
            ParentRemoteDevice.PropertyChanged -= DmxPersonalityModule_PropertyChanged;
        var personality = waitingFor;
        if (personality is not null)
            personality.PropertyChanged -= Pers_PropertyChanged;
        waitingFor = null;
    }

    private void DmxPersonalityModule_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        // the personality module tells its CurrentPersonality, a remote device its PersonalityModel
        if (e.PropertyName != nameof(DMX_PersonalityModule.CurrentPersonality) && e.PropertyName != nameof(AbstractRemoteRDMDevice.PersonalityModel))
            return;
        if (IsDisposed)
            return;

        updateParameterValues();
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.DMX_PERSONALITY:
                updateParameterValues();
                break;
        }
    }
    private void updateParameterValues()
    {
        if (dmxPersonalityModule is null && ParentRemoteDevice is not null)
        {
            dmxPersonalityModule = ParentRemoteDevice.Modules?.OfType<DMX_PersonalityModule>().FirstOrDefault();
            if (dmxPersonalityModule is not null)
                dmxPersonalityModule.PropertyChanged += DmxPersonalityModule_PropertyChanged;
        }
        if (ParentRemoteDevice is not null)
        {
            // the personality model may not be read yet: the slots come with it
            if (CurrentPersonality is not RemotePersonality pers)
                return;
            if (!pers.AllDataPulled)
            {
                var previous = Interlocked.Exchange(ref waitingFor, pers);
                if (previous is not null)
                    previous.PropertyChanged -= Pers_PropertyChanged;
                pers.PropertyChanged -= Pers_PropertyChanged;
                pers.PropertyChanged += Pers_PropertyChanged;
            }
            else
                OnPropertyChanged(nameof(Slots));
            return;
        }
        if (ParentGeneratedDevice is null)
            return;

        // the slots in the order of their IDs, which do not have to be 0 to n-1
        var slots = (IEnumerable<Slot>)this.Slots?.Values.OrderBy(s => s.SlotId) ?? Array.Empty<Slot>();
        var slotInfos = new List<RDMSlotInfo>();
        var slotDesc = new ConcurrentDictionary<object, object>();
        var slotDefault = new List<RDMDefaultSlotValue>();
        foreach (Slot slot in slots)
        {
            slotInfos.Add(new RDMSlotInfo(slot.SlotId, slot.Type, slot.Category));
            slotDesc.TryAdd(slot.SlotId, new RDMSlotDescription(slot.SlotId, slot.Description));
            slotDefault.Add(new RDMDefaultSlotValue(slot.SlotId, slot.DefaultValue));
        }
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SLOT_INFO, slotInfos.ToArray());
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.SLOT_DESCRIPTION, slotDesc);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DEFAULT_SLOT_VALUE, slotDefault.ToArray());
        OnPropertyChanged(nameof(Slots));
    }

    private void Pers_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not RemotePersonality pers || e.PropertyName != nameof(pers.AllDataPulled) || !pers.AllDataPulled)
            return;
        pers.PropertyChanged -= Pers_PropertyChanged;
        Interlocked.CompareExchange(ref waitingFor, null, pers);
        OnPropertyChanged(nameof(Slots));
    }
}