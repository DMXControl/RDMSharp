using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.RDM.Device.Module;

public sealed class ProxiedDevicesModule : AbstractParameterIDModule
{
    private const string _moduleName = "ProxiedDevices";
    private const string _moduleDisplayName = "Proxied Devices";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.PROXIED_DEVICES,
        ERDM_Parameter.PROXIED_DEVICES_COUNT
    };

    public override string DisplayName => _moduleDisplayName;

    public IReadOnlyCollection<UID> DeviceUIDs
    {
        get
        {
            List<UID> uidList = new List<UID>();
            if (this.ParentDevice.TryGetParameterValue(ERDM_Parameter.PROXIED_DEVICES, out object proxiedDevices))
            {
                if (proxiedDevices is RDMProxiedDevices obj)
                    if (obj.Devices is not null)
                        uidList.AddRange(obj.Devices.ToList());
            }
            return uidList.AsReadOnly();
        }
    }
    /// <summary>The pages of PROXIED_DEVICES a controller has not read yet, with the list they were made of.</summary>
    private sealed class Transaction
    {
        public readonly ConcurrentQueue<byte[]> Pages = new ConcurrentQueue<byte[]>();
        public readonly IReadOnlyCollection<UID> Devices;
        public readonly DateTime Created = DateTime.UtcNow;
        public Transaction(IReadOnlyCollection<UID> devices) => Devices = devices;
        /// <summary>A controller that does not read all pages in time starts again, as does one whose list changed meanwhile.</summary>
        public bool IsStale(IReadOnlyCollection<UID> devices) => (DateTime.UtcNow - Created) > TransactionTimeout || !Devices.SequenceEqual(devices);
    }
    /// <summary>After this time the pages a controller did not read are dropped and the list is sent from the start.</summary>
    public static TimeSpan TransactionTimeout { get; set; } = TimeSpan.FromSeconds(5);
    /// <summary>The most UIDs in one response (PDL 0xE4).</summary>
    private const int UIDS_PER_PAGE = 38;
    private readonly ConcurrentDictionary<UID, Transaction> proxiedDevicesOngoingTransaktions = new ConcurrentDictionary<UID, Transaction>();
    public ProxiedDevicesModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    public ProxiedDevicesModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES, new RDMProxiedDevices());
        this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES_COUNT, new RDMProxiedDeviceCount(0, false));
    }

    protected override async void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        try
        {
            switch (parameter)
            {
                case ERDM_Parameter.PROXIED_DEVICES:
                    OnPropertyChanged(nameof(DeviceUIDs));
                    break;

                case ERDM_Parameter.PROXIED_DEVICES_COUNT:
                    if (newValue is RDMProxiedDeviceCount proxiedDeviceCount && proxiedDeviceCount.ListChange)
                        if (this.ParentRemoteDevice is not null)
                            await this.ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.PROXIED_DEVICES);
                    break;
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex);
        }
    }
    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is null)
            return false;
        switch (parameter)
        {
            case ERDM_Parameter.PROXIED_DEVICES:
            case ERDM_Parameter.PROXIED_DEVICES_COUNT:
                return true; // These parameters are handled by this module.
        }
        return false; // Default case, not handled by this module.
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        // both parameters are GET only (E1.20 8.4.1, 8.4.2)
        if (message.Command is not ERDM_Command.GET_COMMAND)
            return response(message, ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);

        switch (message.Parameter)
        {
            case ERDM_Parameter.PROXIED_DEVICES:
                var devices = DeviceUIDs;
                // a transaction of an earlier list, or one the controller left, is not continued
                if (proxiedDevicesOngoingTransaktions.TryGetValue(message.SourceUID, out Transaction transaction) && transaction.IsStale(devices))
                {
                    proxiedDevicesOngoingTransaktions.TryRemove(message.SourceUID, out _);
                    transaction = null;
                }
                if (transaction is null)
                {
                    transaction = new Transaction(devices);
                    // E1.20 8.4.2: without proxied devices the answer is an ACK without data
                    if (devices.Count == 0)
                        transaction.Pages.Enqueue(Array.Empty<byte>());
                    foreach (var chunk in devices.Chunk(UIDS_PER_PAGE))
                        transaction.Pages.Enqueue(new RDMProxiedDevices(chunk).ToPayloadData());
                    proxiedDevicesOngoingTransaktions[message.SourceUID] = transaction;
                }
                if (!transaction.Pages.TryDequeue(out byte[] page))
                {
                    proxiedDevicesOngoingTransaktions.TryRemove(message.SourceUID, out _);
                    return response(message, ERDM_NackReason.HARDWARE_FAULT);
                }
                var answer = response(message);
                answer.ParameterData = page;
                // every page but the last is ACK_OVERFLOW: the controller asks again for the rest
                if (!transaction.Pages.IsEmpty)
                    answer.PortID_or_Responsetype = (byte)ERDM_ResponseType.ACK_OVERFLOW;
                else
                {
                    proxiedDevicesOngoingTransaktions.TryRemove(message.SourceUID, out _);
                    this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES_COUNT, new RDMProxiedDeviceCount((ushort)devices.Count, false));
                }
                return answer;

            case ERDM_Parameter.PROXIED_DEVICES_COUNT:
                if (!ParentGeneratedDevice.TryGetParameterValue(ERDM_Parameter.PROXIED_DEVICES_COUNT, out object count) || count is not RDMProxiedDeviceCount proxiedDeviceCount)
                    proxiedDeviceCount = new RDMProxiedDeviceCount((ushort)DeviceUIDs.Count, false);
                var countAnswer = response(message);
                countAnswer.ParameterData = proxiedDeviceCount.ToPayloadData();
                return countAnswer;
        }
        return response(message, ERDM_NackReason.HARDWARE_FAULT);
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

    private List<UID> currentDevices()
    {
        if (ParentGeneratedDevice?.TryGetParameterValue(ERDM_Parameter.PROXIED_DEVICES, out object value) == true && value is RDMProxiedDevices devices && devices.Devices is not null)
            return devices.Devices.ToList();
        return new List<UID>();
    }

    private readonly object devicesLock = new();
    public void AddProxiedDevices(params UID[] deviceUIDs)
    {
        if (ParentGeneratedDevice is null)
            return;
        bool changed = false;
        // read, changed and written as one step: two discoveries at the same time must not lose a device of the other
        lock (devicesLock)
        {
            var devicesList = currentDevices();
            foreach (var deviceUID in deviceUIDs)
            {
                if (!devicesList.Contains(deviceUID))
                {
                    devicesList.Add(deviceUID);
                    changed = true;
                }
            }
            if (changed)
            {
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES, new RDMProxiedDevices(devicesList.ToArray()));
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES_COUNT, new RDMProxiedDeviceCount((ushort)devicesList.Count, true));
            }
        }
        if (changed)
            OnPropertyChanged(nameof(DeviceUIDs));
    }
    public void RemoveProxiedDevices(params UID[] deviceUIDs)
    {
        if (ParentGeneratedDevice is null)
            return;
        bool changed = false;
        // read, changed and written as one step: two discoveries at the same time must not lose a device of the other
        lock (devicesLock)
        {
            var devicesList = currentDevices();
            foreach (var deviceUID in deviceUIDs)
            {
                if (devicesList.Contains(deviceUID))
                {
                    devicesList.Remove(deviceUID);
                    changed = true;
                }
            }
            if (changed)
            {
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES, new RDMProxiedDevices(devicesList.ToArray()));
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.PROXIED_DEVICES_COUNT, new RDMProxiedDeviceCount((ushort)devicesList.Count, true));
            }
        }
        if (changed)
            OnPropertyChanged(nameof(DeviceUIDs));
    }
}