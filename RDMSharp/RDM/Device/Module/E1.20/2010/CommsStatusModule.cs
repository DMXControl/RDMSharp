using RDMSharp.PayloadObject;
using System;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// COMMS_STATUS (E1.20 10.3.2): counts of RDM packets the device received damaged: too short, with a wrong length,
/// with a wrong checksum. Each count stops at 0xFFFF. A SET without data clears the counts. Root device only.
/// </summary>
public sealed class CommsStatusModule : AbstractParameterIDModule
{
    private const string _moduleName = "CommsStatus";
    private const string _moduleDisplayName = "Communication Status";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.COMMS_STATUS };

    public override string DisplayName => _moduleDisplayName;

    private readonly object sync = new object();
    private RDMCommunicationStatus _status;

    /// <summary>The counts, <c>null</c> until known.</summary>
    public RDMCommunicationStatus Status
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.COMMS_STATUS, out object value) == true && value is RDMCommunicationStatus status)
                return status;
            return ParentRemoteDevice is null ? _status : null;
        }
    }

    public CommsStatusModule(ushort shortMessage = 0, ushort lengthMismatch = 0, ushort checksumFail = 0) : base(
        _moduleName,
        _moduleParameters)
    {
        _status = new RDMCommunicationStatus(shortMessage, lengthMismatch, checksumFail);
    }
    public CommsStatusModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        lock (sync)
            device.setParameterValue(ERDM_Parameter.COMMS_STATUS, _status);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.COMMS_STATUS)
            OnPropertyChanged(nameof(Status));
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.COMMS_STATUS && command == ERDM_Command.SET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.COMMS_STATUS && message.Command == ERDM_Command.SET_COMMAND)
        {
            if (message.PDL != 0)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            change(_ => new RDMCommunicationStatus());
            return response(message);
        }
        return base.handleRequest(message);
    }

    private void change(Func<RDMCommunicationStatus, RDMCommunicationStatus> change)
    {
        lock (sync)
        {
            _status = change(_status);
            ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.COMMS_STATUS, _status);
        }
    }
    private static ushort next(ushort count) => count == ushort.MaxValue ? count : (ushort)(count + 1);

    /// <summary>A generated device received a packet shorter than a valid RDM packet.</summary>
    public void CountShortMessage() => change(s => new RDMCommunicationStatus(next(s.ShortMessage), s.LengthMismatch, s.ChecksumFail));
    /// <summary>A generated device received a packet whose length differs from its Message Length field.</summary>
    public void CountLengthMismatch() => change(s => new RDMCommunicationStatus(s.ShortMessage, next(s.LengthMismatch), s.ChecksumFail));
    /// <summary>A generated device received a packet with a wrong checksum.</summary>
    public void CountChecksumFail() => change(s => new RDMCommunicationStatus(s.ShortMessage, s.LengthMismatch, next(s.ChecksumFail)));

    /// <summary>Clears the counts.</summary>
    public async Task<bool> Clear()
    {
        if (ParentGeneratedDevice is not null)
        {
            change(_ => new RDMCommunicationStatus());
            return true;
        }
        if (ParentRemoteDevice is null)
            return false;
        if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.COMMS_STATUS))
            return false;
        // the counts are only in the GET: read them again
        await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.COMMS_STATUS);
        return true;
    }

    /// <summary>Reads the counts again.</summary>
    public async Task Refresh()
    {
        if (ParentRemoteDevice is not null)
            await ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.COMMS_STATUS);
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
