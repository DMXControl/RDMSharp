using System;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The CRC of File Transfer Control (E1.37-4, Section 10, Appendix D): CRC-16/MODBUS (polynomial 0xA001 reflected, start 0xFFFF) as the
/// table based function of the standard returns it, the low byte of the register first. It is sent big-endian like any other field, so
/// the file of the example of the standard (EC EF 7B F0 00 00 00 03 04 6E D8 CF 05 F0 E0 CF) has the FileCRC 0xB3DD.
/// </summary>
public static class FtcCrc
{
    public static ushort Calculate(ReadOnlySpan<byte> data)
    {
        ushort register = 0xFFFF;
        foreach (byte b in data)
        {
            register ^= b;
            for (int bit = 0; bit < 8; bit++)
                register = (register & 1) != 0 ? (ushort)((register >> 1) ^ 0xA001) : (ushort)(register >> 1);
        }
        return (ushort)((register << 8) | (register >> 8));
    }

    /// <summary>The PacketCRC of a Parameter Data: over all bytes but the last two (the PacketCRC itself).</summary>
    public static ushort CalculatePacketCrc(ReadOnlySpan<byte> parameterData)
        => parameterData.Length < 2 ? Calculate(ReadOnlySpan<byte>.Empty) : Calculate(parameterData[..^2]);
}
