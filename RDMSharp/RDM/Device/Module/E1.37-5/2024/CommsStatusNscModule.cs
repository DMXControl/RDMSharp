using RDMSharp.PayloadObject;
using System;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// COMMS_STATUS_NSC (E1.37-5): statistics of the DMX packets (null start code) the device received: the additive checksum and
/// the slot count of the most recent packet, the packet count, the lowest and highest slot count and the packets with an error.
/// A device supports a part of them only, the others are <c>null</c>. A SET without data clears them. Root device only.
/// </summary>
public sealed class CommsStatusNscModule : AbstractParameterIDModule
{
    private const string _moduleName = "CommsStatusNsc";
    private const string _moduleDisplayName = "DMX Statistics";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.COMMS_STATUS_NSC };

    /// <summary>The highest count: 0xFFFFFFFF means "not supported".</summary>
    public const uint MaxCount = 0xFFFFFFFE;

    public override string DisplayName => _moduleDisplayName;

    private readonly object sync = new object();
    private readonly bool _checksum, _packetCount, _slotCounts, _errorCount;
    private GetCommunicationStatusNullStartCodeResponse _status;
    /// <summary>A packet was counted since the statistics were cleared: the lowest and highest slot count are its own before.</summary>
    private bool _received;

    /// <summary>The statistics, <c>null</c> until known.</summary>
    public GetCommunicationStatusNullStartCodeResponse Status
    {
        get
        {
            if (ParentDevice?.TryGetParameterValue(ERDM_Parameter.COMMS_STATUS_NSC, out object value) == true && value is GetCommunicationStatusNullStartCodeResponse status)
                return status;
            return ParentRemoteDevice is null ? _status : null;
        }
    }

    /// <summary>A generated device with the statistics it supports, all 0.</summary>
    public CommsStatusNscModule(bool checksum = true, bool packetCount = true, bool slotCounts = true, bool errorCount = true) : base(
        _moduleName,
        _moduleParameters)
    {
        _checksum = checksum;
        _packetCount = packetCount;
        _slotCounts = slotCounts;
        _errorCount = errorCount;
        _status = cleared();
    }
    public CommsStatusNscModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    private GetCommunicationStatusNullStartCodeResponse cleared()
        => new GetCommunicationStatusNullStartCodeResponse(
            _checksum ? 0u : null,
            _packetCount ? 0u : null,
            _slotCounts ? (ushort)0 : null,
            _slotCounts ? (ushort)0 : null,
            _slotCounts ? (ushort)0 : null,
            _errorCount ? 0u : null);

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        lock (sync)
            device.setParameterValue(ERDM_Parameter.COMMS_STATUS_NSC, _status);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.COMMS_STATUS_NSC)
            OnPropertyChanged(nameof(Status));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.COMMS_STATUS_NSC && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.COMMS_STATUS_NSC && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.PDL != 0)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            reset();
            return response(message);
        }
        return base.handleRequest(message);
    }

    private void set(GetCommunicationStatusNullStartCodeResponse status)
    {
        lock (sync)
        {
            _status = status;
            ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.COMMS_STATUS_NSC, _status);
        }
    }
    private void reset()
    {
        lock (sync)
        {
            _received = false;
            set(cleared());
        }
    }
    private static uint? next(uint? count) => count is uint c ? (c >= MaxCount ? MaxCount : c + 1) : null;

    /// <summary>
    /// A generated device received a DMX packet of <paramref name="slotCount"/> slots whose slots add up to
    /// <paramref name="additiveChecksum"/>.
    /// </summary>
    public void CountPacket(ushort slotCount, uint additiveChecksum) => CountPacket((int)slotCount, additiveChecksum);

    /// <summary>The highest slot count reported: a longer packet counts as 65534 (E1.37-5 4.9).</summary>
    public const ushort MaxSlotCount = 0xFFFE;

    /// <summary>
    /// A generated device received a DMX packet of <paramref name="slotCount"/> slots (any length, above <see cref="MaxSlotCount"/>
    /// reported as <see cref="MaxSlotCount"/>) whose slots add up to <paramref name="additiveChecksum"/>.
    /// </summary>
    public void CountPacket(int slotCount, uint additiveChecksum)
    {
        ushort slots = (ushort)Math.Clamp(slotCount, 0, MaxSlotCount);
        lock (sync)
        {
            var s = _status;
            bool first = !_received;
            _received = true;
            set(new GetCommunicationStatusNullStartCodeResponse(
                s.AdditiveChecksumOfMostRecentPacket is null ? null : additiveChecksum,
                next(s.PacketCount),
                s.MostRecentSlotCount is null ? null : slots,
                s.MinimumSlotCount is ushort min ? (first ? slots : Math.Min(min, slots)) : null,
                s.MaximumSlotCount is ushort max ? (first ? slots : Math.Max(max, slots)) : null,
                s.NumberOfPacketsWithAnError));
        }
    }
    /// <summary>A generated device received a DMX packet with an error.</summary>
    public void CountError()
    {
        lock (sync)
        {
            var s = _status;
            set(new GetCommunicationStatusNullStartCodeResponse(s.AdditiveChecksumOfMostRecentPacket, s.PacketCount, s.MostRecentSlotCount,
                s.MinimumSlotCount, s.MaximumSlotCount, next(s.NumberOfPacketsWithAnError)));
        }
    }

    /// <summary>Clears the statistics.</summary>
    public async Task<bool> Clear()
    {
        if (ParentGeneratedDevice is not null)
        {
            reset();
            return true;
        }
        if (ParentRemoteDevice is null)
            return false;
        if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.COMMS_STATUS_NSC))
            return false;
        // the statistics are only in the GET: read them again
        await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.COMMS_STATUS_NSC);
        return true;
    }

    /// <summary>Reads the statistics again.</summary>
    public async Task Refresh()
    {
        if (ParentRemoteDevice is not null)
            await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.COMMS_STATUS_NSC);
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
