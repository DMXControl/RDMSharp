using RDMSharp.PayloadObject;

namespace RDMSharpTests.RDM.PayloadObject;

public class RDMRealTimeClockTest
{
    [Test]
    public void CompareTests()
    {
        RDMRealTimeClock rtc1 = new RDMRealTimeClock(year: 2023, month: 5, day: 20, hour: 15, minute: 30, second: 45);
        RDMRealTimeClock rtc2 = new RDMRealTimeClock(year: 2023, month: 4, day: 20, hour: 15, minute: 30, second: 45);
        RDMRealTimeClock rtc3 = new RDMRealTimeClock(year: 2024, month: 6, day: 21, hour: 16, minute: 31, second: 46);
        Assert.That(rtc1.CompareTo(rtc2), Is.EqualTo(1));
        Assert.That(rtc1.CompareTo(rtc3), Is.EqualTo(-1));
        Assert.That(rtc1.CompareTo(rtc1), Is.Zero);
    }

    /// <summary>E1.20-2025 Table 10-2: hour 24 is the end of the day, seconds 60 and 61 are leap seconds.</summary>
    [Test]
    public void EndOfDayAndLeapSeconds()
    {
        var leap = new RDMRealTimeClock(year: 2016, month: 12, day: 31, hour: 23, minute: 59, second: 60);
        var endOfDay = new RDMRealTimeClock(year: 2024, month: 2, day: 29, hour: 24, minute: 0, second: 0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leap.Second, Is.EqualTo(60));
            Assert.That(leap.Date, Is.EqualTo(new DateTime(2016, 12, 31, 23, 59, 59)));
            Assert.That(leap.ToPayloadData()[^1], Is.EqualTo(60));
            Assert.That(new RDMRealTimeClock(second: 61).Second, Is.EqualTo(61));
            Assert.That(endOfDay.Hour, Is.EqualTo(24));
            Assert.That(endOfDay.Date, Is.EqualTo(new DateTime(2024, 3, 1, 0, 0, 0)));
        }
    }

    [Test]
    public void ExceptionTests()
    {
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(year: 2000); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(month: 13); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(month: 0); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(day: 32); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(day: 0); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(hour: 25); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(minute: 60); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(second: 62); });
        Assert.Throws(typeof(ArgumentOutOfRangeException), () => { new RDMRealTimeClock(year: 2000, month: 2, day: 30); });
        Assert.Throws(typeof(ArgumentException), () => { new RDMRealTimeClock(year: 2023, month: 5, day: 20, hour: 15, minute: 30, second: 45).CompareTo(DateTime.Now); });
    }
}