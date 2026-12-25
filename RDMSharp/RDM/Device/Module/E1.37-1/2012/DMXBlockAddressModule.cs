using RDMSharp.PayloadObject;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// DMX_BLOCK_ADDRESS (E1.37-1 3.1): the DMX addresses of all sub-devices at once. Root device only.
/// <list type="bullet">
/// <item>GET: the sum of the footprints of the sub-devices and the address of the first one, if they follow each other without a gap;
/// 0xFFFF if they do not (or have no footprint).</item>
/// <item>SET: a base address 1-512 gives the sub-devices addresses one after the other; a block that does not fit into 512 slots is
/// rejected.</item>
/// </list>
/// A generated device takes the sub-devices that have a <see cref="DMX_StartAddressModule"/>, with the footprint of their DEVICE_INFO.
/// </summary>
public sealed class DMXBlockAddressModule : AbstractParameterIDModule
{
    private const string _moduleName = "DMXBlockAddress";
    private const string _moduleDisplayName = "DMX Block Address";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.DMX_BLOCK_ADDRESS };
    /// <summary>The base address if the sub-devices are not addressed one after the other.</summary>
    public const ushort NotConsecutive = 0xFFFF;

    public override string DisplayName => _moduleDisplayName;

    /// <summary>The footprint and the base address, <c>null</c> until known.</summary>
    public RDMDMXBlockAddress BlockAddress
    {
        get
        {
            if (ParentGeneratedDevice is not null)
                return compute();
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.DMX_BLOCK_ADDRESS, out object value) == true && value is RDMDMXBlockAddress block)
                return block;
            return null;
        }
    }
    /// <summary>The address of the first sub-device, <c>null</c> if unknown or not one after the other.</summary>
    public ushort? BaseAddress => BlockAddress is RDMDMXBlockAddress block && block.BaseDMX512Address != NotConsecutive ? block.BaseDMX512Address : null;

    public DMXBlockAddressModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    public DMXBlockAddressModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        device.setParameterValue(ERDM_Parameter.DMX_BLOCK_ADDRESS, compute());
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.DMX_BLOCK_ADDRESS)
        {
            OnPropertyChanged(nameof(BlockAddress));
            OnPropertyChanged(nameof(BaseAddress));
        }
    }

    /// <summary>The sub-devices of a generated device with a DMX address and their footprint, by sub-device number.</summary>
    private IReadOnlyList<(DMX_StartAddressModule Address, ushort Footprint)> subDevices()
        => (ParentGeneratedDevice?.SubDevices ?? (IReadOnlyCollection<IRDMDevice>)System.Array.Empty<IRDMDevice>())
            .OfType<AbstractGeneratedRDMDevice>()
            .Where(d => d.Subdevice != SubDevice.Root) // the list has the root device as well
            .OrderBy(d => (ushort)d.Subdevice)
            .Select(d => (Address: d.Modules.OfType<DMX_StartAddressModule>().FirstOrDefault(), Footprint: d.DeviceInfo?.Dmx512Footprint ?? 0))
            .Where(d => d.Address is not null)
            .ToList();

    private RDMDMXBlockAddress compute()
    {
        var devices = subDevices().Where(d => d.Footprint > 0).ToList();
        int total = devices.Sum(d => d.Footprint);
        if (total == 0)
            return new RDMDMXBlockAddress(0, NotConsecutive);
        int expected = devices[0].Address.DMXAddress ?? 0;
        ushort first = (ushort)expected;
        foreach (var (address, footprint) in devices)
        {
            if (address.DMXAddress != expected)
                return new RDMDMXBlockAddress((ushort)total, NotConsecutive);
            expected += footprint;
        }
        return new RDMDMXBlockAddress((ushort)total, first);
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.DMX_BLOCK_ADDRESS)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.DMX_BLOCK_ADDRESS)
        {
            if (message.Command == ERDM_Command.GET_COMMAND)
            {
                // the addresses of the sub-devices may have changed since: answered with the current block
                ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DMX_BLOCK_ADDRESS, compute());
                return null;
            }
            if (message.Command == ERDM_Command.SET_COMMAND)
            {
                if (message.PDL != 2 || message.Value is not ushort address)
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                if (!assign(address))
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                return response(message);
            }
        }
        return base.handleRequest(message);
    }

    /// <summary>Gives the sub-devices of a generated device addresses one after the other from <paramref name="baseAddress"/>.</summary>
    private bool assign(ushort baseAddress)
    {
        var devices = subDevices();
        int total = devices.Sum(d => d.Footprint);
        if (baseAddress < 1 || baseAddress > 512 || total == 0 || baseAddress + total - 1 > 512)
            return false;
        int address = baseAddress;
        foreach (var (module, footprint) in devices)
        {
            if (footprint == 0)
                continue;
            module.DMXAddress = (ushort)address;
            address += footprint;
        }
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.DMX_BLOCK_ADDRESS, compute());
        return true;
    }

    /// <summary>Addresses the sub-devices one after the other from <paramref name="baseAddress"/> (1-512).</summary>
    public async Task<bool> SetBaseAddress(ushort baseAddress)
    {
        if (ParentGeneratedDevice is not null)
            return assign(baseAddress);
        if (ParentRemoteDevice is null)
            return false;
        if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.DMX_BLOCK_ADDRESS, baseAddress))
            return false;
        // the block and the addresses of the sub-devices changed: read them again
        await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.DMX_BLOCK_ADDRESS);
        foreach (var subDevice in ParentRemoteDevice.SubDevices?.OfType<AbstractRemoteRDMDevice>() ?? Enumerable.Empty<AbstractRemoteRDMDevice>())
            _ = subDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.DMX_START_ADDRESS);
        return true;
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
