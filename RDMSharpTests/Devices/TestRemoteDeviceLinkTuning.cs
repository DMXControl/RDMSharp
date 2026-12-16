using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.Devices;

/// <summary>
/// A remote device behind a slow link (a gateway that shares a narrow radio link between many devices) can change when it is taken
/// for absent, when it is asked whether it is still there and how often its values are read again. The defaults are the global ones.
/// </summary>
public class TestRemoteDeviceLinkTuning
{
    private sealed class DefaultDevice : AbstractMockDevice
    {
        public DefaultDevice(UID uid) : base(uid) { }
        public TimeSpan LostTime => PresentLostTime;
        public double ProbeFraction => PresentProbeFraction;
        public double Factor => UpdateTimeFactor;
        protected override AbstractMockSubDevice createSubDevice(UID uid, SubDevice subDevice) => new MockSubDevice(uid, subDevice);
        protected override void OnDispose() { }
    }

    private sealed class SlowLinkDevice : AbstractMockDevice
    {
        public SlowLinkDevice(UID uid) : base(uid) { }
        public TimeSpan LostTime => PresentLostTime;
        public double ProbeFraction => PresentProbeFraction;
        public double Factor => UpdateTimeFactor;
        protected override TimeSpan PresentLostTime => TimeSpan.FromMinutes(2.5);
        protected override double PresentProbeFraction => 0.5;
        protected override double UpdateTimeFactor => 10;
        protected override AbstractMockSubDevice createSubDevice(UID uid, SubDevice subDevice) => new MockSubDevice(uid, subDevice);
        protected override void OnDispose() { }
    }

    [Test]
    public void TestDefaultsAreTheGlobalOnes()
    {
        using var device = new DefaultDevice(new UID(0x7FF0, 0x00006101));
        Assert.That(device.LostTime, Is.EqualTo(TimeSpan.FromMilliseconds(GlobalTimers.Instance.PresentLostTime)));
        Assert.That(device.ProbeFraction, Is.EqualTo(0.9));
        Assert.That(device.Factor, Is.EqualTo(1));
    }

    [Test]
    public void TestDeviceCanChangeTheTimes()
    {
        using var device = new SlowLinkDevice(new UID(0x7FF0, 0x00006102));
        Assert.That(device.LostTime, Is.EqualTo(TimeSpan.FromMinutes(2.5)));
        Assert.That(device.ProbeFraction, Is.EqualTo(0.5));
        Assert.That(device.Factor, Is.EqualTo(10));
    }
}
