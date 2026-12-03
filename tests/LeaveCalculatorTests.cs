using LeaveManagement.Services;
using Xunit;

namespace LeaveManagement.Tests;

public class LeaveCalculatorTests
{
    [Fact]
    public void BusinessDays_MondayToFridayCountsFive()
    {
        var start = new DateTime(2026, 1, 5); // Monday
        var end = new DateTime(2026, 1, 9);   // Friday
        Assert.Equal(5, LeaveCalculator.BusinessDays(start, end));
    }

    [Fact]
    public void BusinessDays_ExcludesWeekends()
    {
        var start = new DateTime(2026, 1, 2); // Friday
        var end = new DateTime(2026, 1, 5);   // Monday
        Assert.Equal(2, LeaveCalculator.BusinessDays(start, end));
    }

    [Fact]
    public void BusinessDays_EndBeforeStart_ReturnsZero()
    {
        var start = new DateTime(2026, 1, 10);
        var end = new DateTime(2026, 1, 5);
        Assert.Equal(0, LeaveCalculator.BusinessDays(start, end));
    }

    [Fact]
    public void BusinessDays_WeekendOnly_ReturnsZero()
    {
        var start = new DateTime(2026, 1, 3); // Saturday
        var end = new DateTime(2026, 1, 4);   // Sunday
        Assert.Equal(0, LeaveCalculator.BusinessDays(start, end));
    }

    [Theory]
    [InlineData(5, 9, 7, 12, true)]   // overlap inside
    [InlineData(5, 9, 9, 12, true)]   // touch on boundary
    [InlineData(5, 9, 10, 12, false)] // no overlap
    [InlineData(5, 9, 1, 4, false)]    // before
    [InlineData(5, 9, 1, 15, true)]    // fully contains
    public void Overlaps(int aStart, int aEnd, int bStart, int bEnd, bool expected)
    {
        var result = LeaveCalculator.Overlaps(
            new DateTime(2026, 1, aStart), new DateTime(2026, 1, aEnd),
            new DateTime(2026, 1, bStart), new DateTime(2026, 1, bEnd));
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("08:00", "17:00", 9.0)]
    [InlineData("16:00", "17:30", 1.5)]
    [InlineData("09:00", "09:00", 0.0)]
    [InlineData("17:00", "16:00", 0.0)]
    public void HoursBetween(string from, string to, decimal expected)
    {
        var f = TimeSpan.Parse(from);
        var t = TimeSpan.Parse(to);
        Assert.Equal(expected, LeaveCalculator.HoursBetween(f, t));
    }

    [Fact]
    public void FormatTime_RendersTwelveHourTime()
    {
        Assert.Equal("4:30 PM", LeaveCalculator.FormatTime(new TimeSpan(16, 30, 0)));
    }
}
