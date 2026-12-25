using Microsoft.Extensions.Logging;
using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// DEVICE_INFO_OFFSTAGE (E1.37-5): the DEVICE_INFO the device would have in another personality (footprint, sub-devices,
/// sensors), without switching to it. A generated device answers it for the root and its own personalities.
/// </summary>
public sealed class DeviceInfoOffstageModule : AbstractParameterIDModule
{
    private const string _moduleName = "DeviceInfoOffstage";
    private const string _moduleDisplayName = "Device Info Offstage";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.DEVICE_INFO_OFFSTAGE };

    public override string DisplayName => _moduleDisplayName;

    private readonly ConcurrentDictionary<byte, RDMDeviceInfo> infos = new ConcurrentDictionary<byte, RDMDeviceInfo>();

    /// <summary>The DEVICE_INFO of the root per personality, as far as read (<see cref="Request"/>).</summary>
    public IReadOnlyDictionary<byte, RDMDeviceInfo> Infos => infos;

    /// <summary>The description of a personality (DMX_PERSONALITY_DESCRIPTION), <c>null</c> if not known.</summary>
    public string PersonalityName(byte personality)
    {
        if (ParentDevice?.TryGetParameterValue(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, out object value) == true
            && value is ConcurrentDictionary<object, object> dict && dict.TryGetValue(personality, out object description)
            && description is RDMDMXPersonalityDescription d && !string.IsNullOrWhiteSpace(d.Description))
            return d.Description;
        return null;
    }

    /// <summary>How many personalities the device has (DEVICE_INFO).</summary>
    public byte PersonalityCount => ParentDevice?.DeviceInfo?.Dmx512NumberOfPersonalities ?? 0;

    public DeviceInfoOffstageModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    public DeviceInfoOffstageModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    /// <summary>Reads the DEVICE_INFO of the root in <paramref name="personality"/>; <c>null</c> if the device does not answer it.</summary>
    public async Task<RDMDeviceInfo> Request(byte personality)
    {
        RDMDeviceInfo info = null;
        if (ParentGeneratedDevice is not null)
            info = offstage(ParentGeneratedDevice, personality);
        else if (ParentRemoteDevice is not null)
        {
            var answer = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.DEVICE_INFO_OFFSTAGE,
                new GetDeviceInfoOffstageRequest(personality, 0, 0));
            if (answer is GetDeviceInfoOffstageResponse response && response.RootPersonality == personality)
                info = response.DeviceInfo;
        }
        if (info is null)
            return null;
        infos[personality] = info;
        OnPropertyChanged(nameof(Infos));
        return info;
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.DEVICE_INFO)
            OnPropertyChanged(nameof(PersonalityCount));
    }

    /// <summary>The DEVICE_INFO of a generated device in one of its personalities, <c>null</c> if it has no such personality.</summary>
    private static RDMDeviceInfo offstage(AbstractGeneratedRDMDevice device, byte personality)
    {
        var info = device.DeviceInfo;
        var personalities = device.Modules.OfType<DMX_PersonalityModule>().FirstOrDefault()?._generatedPersonalities;
        if (info is null || personalities?.FirstOrDefault(p => p.ID == personality) is not GeneratedPersonality wanted)
            return null;
        ushort footprint = wanted.SlotCount;
        ushort address = footprint == 0 ? (ushort)0xFFFF : info.Dmx512StartAddress is ushort a and >= 1 and <= 512 ? a : (ushort)1;
        return new RDMDeviceInfo(info.RdmProtocolVersionMajor, info.RdmProtocolVersionMinor, info.DeviceModelId,
            info.ProductCategoryCoarse, info.ProductCategoryFine, info.SoftwareVersionId,
            footprint, personality, info.Dmx512NumberOfPersonalities, address, info.SubDeviceCount, info.SensorCount);
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.DEVICE_INFO_OFFSTAGE && command == ERDM_Command.GET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.DEVICE_INFO_OFFSTAGE && message.Command == ERDM_Command.GET_COMMAND)
        {
            if (message.PDL != GetDeviceInfoOffstageRequest.PDL || message.Value is not GetDeviceInfoOffstageRequest request)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (offstage(ParentGeneratedDevice, request.RootPersonality) is not RDMDeviceInfo info)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            if (request.SubDeviceRequested == 0)
            {
                // E1.37-5 4.17: for the root the personality of the sub-device is 0
                if (request.SubDevicePersonalityRequested != 0)
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                var answer = response(message);
                answer.ParameterData = new GetDeviceInfoOffstageResponse(request.RootPersonality, 0, 0, info).ToPayloadData();
                return answer;
            }
            // E1.37-5 4.17: a sub-device the device does not have is out of range
            var subDevice = ParentGeneratedDevice.SubDevices?.OfType<AbstractGeneratedRDMDevice>()
                .FirstOrDefault(sd => sd.Subdevice.ID == request.SubDeviceRequested);
            if (subDevice is null)
                return response(message, ERDM_NackReason.SUB_DEVICE_OUT_OF_RANGE);
            if (offstage(subDevice, request.SubDevicePersonalityRequested) is not RDMDeviceInfo subInfo)
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            var subAnswer = response(message);
            subAnswer.ParameterData = new GetDeviceInfoOffstageResponse(request.RootPersonality, request.SubDeviceRequested, request.SubDevicePersonalityRequested, subInfo).ToPayloadData();
            return subAnswer;
        }
        return base.handleRequest(message);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.SourceUID = request.DestUID;
        message.DestUID = request.SourceUID;
        message.SubDevice = request.SubDevice;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        message.Parameter = request.Parameter;
        return message;
    }
}
