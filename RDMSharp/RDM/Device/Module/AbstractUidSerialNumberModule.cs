using Microsoft.Extensions.Logging;
using System;
using System.Globalization;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// A serial number the device does not send as a parameter but that is part of its UID. Some manufacturers build the device ID of the
/// model ID (DEVICE_INFO) in its upper bits and the serial number in the bits below: when the upper bits are the model ID of the device,
/// the bits below are its serial number (<see cref="SerialNumberBelowModel"/>). It needs no parameter; a manufacturer gives the module
/// for its devices and it is shown like the one of SERIAL_NUMBER. A module of a device whose UID has no serial number is not made.
/// </summary>
public abstract class AbstractUidSerialNumberModule : AbstractParameterIDModule, ISerialNumberModule
{
    private const string _moduleName = "SerialNumber";
    private const string _moduleDisplayName = "Serial Number";

    public override string DisplayName => _moduleDisplayName;

    /// <summary>The serial number of the device, null if its UID has none.</summary>
    public string SerialNumber { get; }

    protected AbstractUidSerialNumberModule(AbstractRemoteRDMDevice remoteDevice, int modelShift, int digits = 0) : base(remoteDevice, _moduleName)
    {
        if (remoteDevice?.DeviceInfo is not { } info)
            return;
        SerialNumber = SerialNumberBelowModel(remoteDevice.UID, info.DeviceModelId, modelShift, digits);
        // in the log, to see later on which devices the rule holds
        if (SerialNumber is not null)
            Logger?.LogInformation("{UID}: model ID 0x{Model:X4} is in the UID, serial number {SerialNumber} taken from the UID",
                remoteDevice.UID, info.DeviceModelId, SerialNumber);
        else
            Logger?.LogInformation("{UID}: model ID 0x{Model:X4} is not in the UID (or the serial number bits are all set), no serial number from the UID",
                remoteDevice.UID, info.DeviceModelId);
    }

    /// <summary>
    /// The serial number in the device ID of <paramref name="uid"/>: the bits below <paramref name="modelShift"/> as a decimal number (at
    /// least <paramref name="digits"/> digits), when the bits from <paramref name="modelShift"/> up are <paramref name="deviceModelId"/>;
    /// null when they are not, or when all bits of the serial number are set (e.g. FFFF).
    /// </summary>
    /// <param name="modelShift">The lowest bit of the model ID in the device ID, 1 to 31 (e.g. 16: 656C:0125066E is model 0x0125, 1646).</param>
    public static string SerialNumberBelowModel(UID uid, ushort deviceModelId, int modelShift, int digits = 0)
    {
        if (modelShift is < 1 or > 31)
            throw new ArgumentOutOfRangeException(nameof(modelShift), modelShift, "1 to 31 bits");
        ulong deviceId = (ulong)uid.DeviceID;
        if (deviceId >> modelShift != deviceModelId)
            return null;
        ulong mask = (1UL << modelShift) - 1;
        ulong serial = deviceId & mask;
        if (serial == mask)
            return null;
        return serial.ToString(CultureInfo.InvariantCulture).PadLeft(Math.Max(digits, 0), '0');
    }
}
