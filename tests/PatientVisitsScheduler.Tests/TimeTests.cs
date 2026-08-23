namespace PatientVisitsScheduler.Tests;

using Xunit;
using PatientVisitsScheduler;

public class TimeTests
{
    [Fact]
    public void Time_FromHours_CalculatesTotalMinutesCorrectly()
    {
        var time = Time.FromHours(2.5);
        Assert.Equal(150, time.TotalMinutes);
        Assert.Equal(2.5, time.TotalHours);
    }

    [Fact]
    public void Time_QuantileRounding_RoundsDownToNearest30Minutes()
    {
        var time = Time.FromMinutes(45); // Should round down to 30 mins
        Assert.Equal(30, time.TotalMinutes);
    }

    [Fact]
    public void Time_FromSlot_And_ToSlot_AreInverse()
    {
        int slot = 14; // 14 * 30 mins = 420 mins (7:00 AM)
        var time = Time.FromSlot(slot);
        
        Assert.Equal(420, time.TotalMinutes);
        Assert.Equal(slot, time.ToSlot());
    }

    [Fact]
    public void Time_ArithmeticOperators_WorkAsExpected()
    {
        var t1 = Time.FromHours(2);
        var t2 = Time.FromHours(1.5);

        Assert.Equal(Time.FromHours(3.5), t1 + t2);
        Assert.Equal(Time.FromHours(0.5), t1 - t2);
        Assert.Equal(Time.FromHours(1), t1 / 2);
    }

    [Fact]
    public void Time_ComparisonOperators_WorkCorrectly()
    {
        var t1 = Time.FromHours(2);
        var t2 = Time.FromHours(3);

        Assert.True(t1 < t2);
        Assert.True(t2 > t1);
        Assert.True(t1 <= t2);
        Assert.True(t1 <= Time.FromHours(2));
    }
}
