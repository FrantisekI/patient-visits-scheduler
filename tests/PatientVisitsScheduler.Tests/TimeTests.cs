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
    public void Time_MultiplicationOperators_WorkInBothOperandOrders()
    {
        var time = Time.FromMinutes(90);

        Assert.Equal(Time.FromMinutes(180), time * 2);
        Assert.Equal(Time.FromMinutes(180), 2 * time);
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
        Assert.True(t2 >= t1);
        Assert.True(t1 >= Time.FromHours(2));
        Assert.Equal(-1, t1.CompareTo(t2));
        Assert.Equal(0, t1.CompareTo(Time.FromHours(2)));
        Assert.Equal(1, t2.CompareTo(t1));
    }

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(30, "00:30")]
    [InlineData(600, "10:00")]
    public void Time_ToString_FormatsHoursAndMinutesWithLeadingZeroes(int minutes, string expected)
    {
        Assert.Equal(expected, Time.FromMinutes(minutes).ToString());
    }

    [Fact]
    public void Time_FromHours_TruncatesFractionalMinutesBeforeQuantizing()
    {
        var time = Time.FromHours(1.99);

        Assert.Equal(90, time.TotalMinutes);
        Assert.Equal(1.5, time.TotalHours);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-30)]
    public void Time_FromMinutes_RejectsNegativeValues(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Time.FromMinutes(minutes));
    }

    [Fact]
    public void Time_SubtractionThatWouldProduceANegativeValue_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Time.FromHours(1) - Time.FromHours(2));
    }
}
