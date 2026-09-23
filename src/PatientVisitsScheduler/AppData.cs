using Google.OrTools.Sat;
using Microsoft.VisualBasic;

namespace PatientVisitsScheduler;


public static class AppData
{
    public const int WorkDaysPerWeek = 5;
    public const int DaysPerWeek = 7;
    public static readonly Time NormalWorkingTimePerDay = Time.FromHours(8);
     public static readonly Time MaxWorkTimeWithoutBreak = Time.FromHours(6);
    public static readonly Time DayLength = Time.FromHours(24);
    public static readonly Time BreakTimeDuration = Time.FromMinutes(30);
    /// How long it takes to get from 1 patient to the other (maybe we will need to parametrize this depending on which patients)
    public static readonly Time MovingTimeDuration = Time.FromMinutes(30);
    public const int MinutesPerHour = 60;
    
    /**
     * What is the smallest time unit we care about - to speed up computing
     * e.g. if set to 30 minutes, no shift can start at 9:15, it needs to start at 9:00 or 9:30
     */
    public const int TimeQuantile = 30;
    
    /// Absolute time when nurses can start working (e.g. 7 * MinutesPerHour means they start 7h after 0:00 that is 7:00) 
    public static readonly Time MinWorkDayStart = Time.FromHours(7);
    /// Absolute time when nurses should stop working (e.g. 19 * MinutesPerHour means they must finish before 19h after 0:00 that is 19:00) 
    public static readonly Time MaxWorkDayEnd = Time.FromHours(18);
    
    
}

public readonly record struct Time : IComparable<Time>
{
    public int TotalMinutes { get; }

    private Time(int totalMinutes)
    {
        if (totalMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalMinutes), "Time cannot be negative.");
        }

        TotalMinutes = (totalMinutes / AppData.TimeQuantile) * AppData.TimeQuantile;

        if (totalMinutes % AppData.TimeQuantile != 0)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[Warning] Time {totalMinutes}m is not aligned to the {AppData.TimeQuantile}m quantile. "+
                $"Rounding to nearest smaller."
            );
        }
    }
    
    public static Time FromMinutes(int minutes) => new(minutes);
    public static Time FromHours(double hours) => new((int)(hours * AppData.MinutesPerHour));
    public static Time FromSlot(int slotIndex) => 
        new(slotIndex * AppData.TimeQuantile);

    /// Explicit domain conversions
    public int ToSlot() => TotalMinutes / AppData.TimeQuantile;
    public double TotalHours => (double)TotalMinutes / AppData.MinutesPerHour;

    /// Standard arithmetic operators
    public static Time operator +(Time a, Time b) => new(a.TotalMinutes + b.TotalMinutes);
    public static Time operator -(Time a, Time b) => new(a.TotalMinutes - b.TotalMinutes);
    public static Time operator *(Time a, int mul) => new(a.TotalMinutes * mul);
    public static Time operator *(int mul, Time a) => a * mul;
    /// Total time is rounded down.
    public static Time operator /(Time a, int div) => new(a.TotalMinutes / div);
    
    public static bool operator <(Time a, Time b) => a.TotalMinutes < b.TotalMinutes;
    public static bool operator >(Time a, Time b) => a.TotalMinutes > b.TotalMinutes;
    public static bool operator <=(Time a, Time b) => a.TotalMinutes <= b.TotalMinutes;
    public static bool operator >=(Time a, Time b) => a.TotalMinutes >= b.TotalMinutes;

    public int CompareTo(Time other) => TotalMinutes.CompareTo(other.TotalMinutes);

    public override string ToString() => 
        $"{TotalMinutes / 60:D2}:{TotalMinutes % 60:D2}";
}
