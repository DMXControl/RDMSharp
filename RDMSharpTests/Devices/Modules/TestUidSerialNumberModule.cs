using RDMSharp.RDM.Device.Module;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>A serial number in the device ID of the UID, below the model ID.</summary>
public class TestUidSerialNumberModule
{
    [TestCase(0x0125066Eu, (ushort)0x0125, 16, 0, "1646")]
    [TestCase(0x012504DFu, (ushort)0x0125, 16, 0, "1247")]
    [TestCase(0x0125024Eu, (ushort)0x0125, 16, 0, "590")]
    [TestCase(0x00500616u, (ushort)0x0005, 20, 5, "01558")]
    [TestCase(0x00500616u, (ushort)0x0050, 16, 0, "1558")]
    public void TheBitsBelowTheModel(uint deviceId, ushort model, int shift, int digits, string expected)
    {
        Assert.That(AbstractUidSerialNumberModule.SerialNumberBelowModel(new UID(0x656C, deviceId), model, shift, digits), Is.EqualTo(expected));
    }

    /// <summary>Another model in the UID, or all bits of the serial number set (e.g. FFFF): no serial number.</summary>
    [TestCase(0x0125066Eu, (ushort)0x0126, 16)]
    [TestCase(0x00500616u, (ushort)0x0005, 16)]
    [TestCase(0x0125FFFFu, (ushort)0x0125, 16)]
    [TestCase(0x005FFFFFu, (ushort)0x0005, 20)]
    public void NoSerialNumber(uint deviceId, ushort model, int shift)
    {
        Assert.That(AbstractUidSerialNumberModule.SerialNumberBelowModel(new UID(0x656C, deviceId), model, shift), Is.Null);
    }

    [TestCase(0)]
    [TestCase(32)]
    public void TheModelStartsAtBit1To31(int shift)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AbstractUidSerialNumberModule.SerialNumberBelowModel(new UID(0x656C, 1), 0, shift));
    }
}
