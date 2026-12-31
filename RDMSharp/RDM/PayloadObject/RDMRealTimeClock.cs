using RDMSharp.Metadata;
using RDMSharp.Metadata.JSON;
using System;
using System.Collections.Generic;

namespace RDMSharp.PayloadObject;

[DataTreeObject(ERDM_Parameter.REAL_TIME_CLOCK, Command.ECommandDublicate.GetResponse)]
[DataTreeObject(ERDM_Parameter.REAL_TIME_CLOCK, Command.ECommandDublicate.SetRequest)]
public class RDMRealTimeClock : AbstractRDMPayloadObject, IComparable
{
    public RDMRealTimeClock(
        ushort year = 2003,
        byte month = 1,
        byte day = 1,
        byte hour = 0,
        byte minute = 0,
        byte second = 0)
    {
        if (year < 2003)
            throw new ArgumentOutOfRangeException($"{nameof(year)} shold be a value between 2003 and 65535 but is {year}");
        if (month < 1 || month > 12)
            throw new ArgumentOutOfRangeException($"{nameof(month)} shold be a value between 1 and 12 but is {month}");
        if (day < 1 || day > 31)
            throw new ArgumentOutOfRangeException($"{nameof(day)} shold be a value between 1 and 31 but is {day}");
        // E1.20-2025 Table 10-2: hour 24 is the end of the day, seconds 60 and 61 allow for leap seconds
        if (hour > 24)
            throw new ArgumentOutOfRangeException($"{nameof(hour)} shold be a value between 0 and 24 but is {hour}");
        if (minute > 59)
            throw new ArgumentOutOfRangeException($"{nameof(minute)} shold be a value between 0 and 59 but is {minute}");
        if (second > 61)
            throw new ArgumentOutOfRangeException($"{nameof(second)} shold be a value between 0 and 61 but is {second}");

        this.Year = year;
        this.Month = month;
        this.Day = day;
        this.Hour = hour;
        this.Minute = minute;
        this.Second = second;

        // DateTime knows neither: a leap second is the last second of its minute, 24:mm is that time of the next day
        this.Date = new DateTime(year, month, day, 0, minute, Math.Min(second, (byte)59)).AddHours(hour);
        this.IsSet = true;
    }

    /// <summary>
    /// The time as it was received. A clock that was never set (or lost its time) answers a time that does not exist or is not allowed,
    /// e.g. only zeros or the year 2000: no error, <see cref="IsSet"/> is then <c>false</c> and the values are kept as they came.
    /// </summary>
    [DataTreeObjectConstructor]
    public RDMRealTimeClock(
        [DataTreeObjectParameter("year")] ushort? year,
        [DataTreeObjectParameter("month")] byte? month,
        [DataTreeObjectParameter("day")] byte? day,
        [DataTreeObjectParameter("hour")] byte? hour,
        [DataTreeObjectParameter("minute")] byte? minute,
        [DataTreeObjectParameter("second")] byte? second)
    {
        this.Year = year ?? 0;
        this.Month = month ?? 0;
        this.Day = day ?? 0;
        this.Hour = hour ?? 0;
        this.Minute = minute ?? 0;
        this.Second = second ?? 0;
        if (this.Year is < 2003 or >= 9999 || this.Month is < 1 or > 12 || this.Day < 1 || this.Day > DateTime.DaysInMonth(this.Year, this.Month)
            || this.Hour > 24 || this.Minute > 59 || this.Second > 61)
            return;
        this.Date = new RDMRealTimeClock(this.Year, this.Month, this.Day, this.Hour, this.Minute, this.Second).Date;
        this.IsSet = true;
    }
    public RDMRealTimeClock(DateTime dateTime)
        : this((ushort)dateTime.Year,
              (byte)dateTime.Month,
              (byte)dateTime.Day,
              (byte)dateTime.Hour,
              (byte)dateTime.Minute,
              (byte)dateTime.Second)
    {

    }

    /// <summary>The time of the clock; <see cref="DateTime.MinValue"/> if it is not set (<see cref="IsSet"/>).</summary>
    public DateTime Date { get; private set; }

    /// <summary>Whether the clock told a time that exists and is allowed (from 2003).</summary>
    public bool IsSet { get; private set; }

    [DataTreeObjectProperty("year", 0)]
    public ushort Year { get; private set; }
    [DataTreeObjectProperty("month", 1)]
    public byte Month { get; private set; }
    [DataTreeObjectProperty("day", 2)]
    public byte Day { get; private set; }
    [DataTreeObjectProperty("hour", 3)]
    public byte Hour { get; private set; }
    [DataTreeObjectProperty("minute", 4)]
    public byte Minute { get; private set; }
    [DataTreeObjectProperty("second", 5)]
    public byte Second { get; private set; }
    public const int PDL = 7;

    public override string ToString()
    {
        return IsSet ? $"{Date:G}" : "Not set";
    }

    public override byte[] ToPayloadData()
    {
        List<byte> data = new List<byte>();
        data.AddRange(Tools.ValueToData(this.Year));
        data.AddRange(Tools.ValueToData(this.Month));
        data.AddRange(Tools.ValueToData(this.Day));
        data.AddRange(Tools.ValueToData(this.Hour));
        data.AddRange(Tools.ValueToData(this.Minute));
        data.AddRange(Tools.ValueToData(this.Second));
        return data.ToArray();
    }

    public int CompareTo(object obj)
    {
        if (obj is RDMRealTimeClock rtc)
        {
            return this.Date.CompareTo(rtc.Date);
        }
        throw new ArgumentException("Object is not a RDMRealTimeClock", nameof(obj));
    }
}