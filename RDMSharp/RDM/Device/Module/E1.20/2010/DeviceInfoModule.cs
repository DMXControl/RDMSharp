using RDMSharp.PayloadObject;
using System;
using System.Linq;

namespace RDMSharp.RDM.Device.Module;

public sealed class DeviceInfoModule : AbstractParameterIDModule
{
    private const string _moduleName = "DeviceInfo";
    private const string _moduleDisplayName = "Device Info";
    private const ERDM_Parameter _moduleParameter = ERDM_Parameter.DEVICE_INFO;

    public override string DisplayName => _moduleDisplayName;
    public RDMDeviceInfo DeviceInfo
    {
        get
        {
            if (ParentDevice is null)
                return null;
            object res;
            if (ParentDevice.TryGetParameterValue(ERDM_Parameter.DEVICE_INFO, out res))
                return (RDMDeviceInfo)res;
            return null;
        }
        internal set
        {
            if (ParentGeneratedDevice is not null)
                ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DEVICE_INFO, value);
        }
    }
    private SoftwareVersionModule softwareVersionModule;
    private DMX_StartAddressModule dmxStartAddressModule;
    private DMX_PersonalityModule dmxPersonalityModule;
    private SensorsModule sensorsModule;

    public DeviceInfoModule() : base(
        _moduleName,
        _moduleParameter)
    {
    }
    public DeviceInfoModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameter)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        softwareVersionModule = device.Modules.OfType<SoftwareVersionModule>().FirstOrDefault();
        dmxStartAddressModule = device.Modules.OfType<DMX_StartAddressModule>().FirstOrDefault();
        dmxPersonalityModule = device.Modules.OfType<DMX_PersonalityModule>().FirstOrDefault();
        sensorsModule = device.Modules.OfType<SensorsModule>().FirstOrDefault();
        updateGeneratedParameterValues();
    }
    protected override void OnRemoteParentDeviceChanged(AbstractRemoteRDMDevice device)
    {
        softwareVersionModule = device.Modules.OfType<SoftwareVersionModule>().FirstOrDefault();
        dmxStartAddressModule = device.Modules.OfType<DMX_StartAddressModule>().FirstOrDefault();
        dmxPersonalityModule = device.Modules.OfType<DMX_PersonalityModule>().FirstOrDefault();
        sensorsModule = device.Modules.OfType<SensorsModule>().FirstOrDefault();
        base.OnRemoteParentDeviceChanged(device);
    }
    private void updateGeneratedParameterValues()
    {
        if (ParentGeneratedDevice is null)
            return;
        this.DeviceInfo = new RDMDeviceInfo(1,
                                       0,
                                       ParentGeneratedDevice.DeviceModelID,
                                       ParentGeneratedDevice.ProductCategoryCoarse,
                                       ParentGeneratedDevice.ProductCategoryFine,
                                       softwareVersionModule?.SoftwareVersionId ?? 0,
                                       dmx512Footprint: dmxPersonalityModule?.CurrentPersonality?.SlotCount ?? 0,
                                       // without personalities (e.g. a splitter): personality 1 of 1 with footprint 0, as such devices answer.
                                       // The define allows 1-255 only, 0 could not be sent at all.
                                       dmx512CurrentPersonality: dmxPersonalityModule?.CurrentPersonality?.ID ?? 1,
                                       dmx512NumberOfPersonalities: dmxPersonalityModule?.PersonalitiesCount ?? 1,
                                       // E1.20 10.5.1: 0xFFFF without a footprint
                                       dmx512StartAddress: (dmxStartAddressModule?.AnsweredAddress ?? ushort.MaxValue),
                                       subDeviceCount: (ushort)(ParentGeneratedDevice.SubDevices?.Where(sd => !sd.Subdevice.IsRoot).Count() ?? 0),
                                       sensorCount: (byte)(sensorsModule?.Sensors?.Count ?? 0));

        OnPropertyChanged(nameof(DeviceInfo));
    }
    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.DEVICE_INFO:
                OnPropertyChanged(nameof(DeviceInfo));
                break;
            case ERDM_Parameter.DMX_PERSONALITY:
            case ERDM_Parameter.DMX_START_ADDRESS:
                if (ParentGeneratedDevice is not null)
                    updateGeneratedParameterValues();
                break;
        }
    }
}