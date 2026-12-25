using RDMSharp.RDM;
using System;

namespace RDMSharp.Extensions.BytesParser;

public class MACAddressBytesStringParser : IBytesParser
{
    private static readonly byte _bytesLength = 18;
    private static readonly string _formatIdentifyer = "mac-address.string";
    private static readonly PDL _payloadDataLength = new PDL(_bytesLength);
    public string FormatIdentifyer => _formatIdentifyer;
    public PDL? PayloadDataLength => _payloadDataLength;

    public object ParseToObject(ref byte[] data)
    {
        if (data.Length < _bytesLength)
            throw new ArgumentException("Data length is less than required for MAC-Address parsing.", nameof(data));

        // a device ends the text with a 0 (e.g. "02:00:00:3A:00:2E\0", 18 bytes); DataToString takes the 18 bytes from data
        var macString = Tools.DataToString(ref data, _bytesLength).TrimEnd('\0', ' ');
        MACAddress macAddress = new MACAddress(macString);

        return macAddress;
    }

    public byte[] ParseToData(object obj)
    {
        if (obj is MACAddress macAddress)
        {
            // 17 characters and the 0 at the end: the 18 bytes of the PDL
            var text = Tools.ValueToData(macAddress.ToString());
            var data = new byte[_bytesLength];
            Array.Copy(text, data, Math.Min(text.Length, _bytesLength - 1));
            return data;
        }
        throw new ArgumentException($"Object is not of type {nameof(MACAddress)}", nameof(obj));
    }
}
