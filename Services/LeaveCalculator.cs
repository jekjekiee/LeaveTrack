namespace LeaveManagement.Services;

/// <summary>
/// Pure date helpers used by controllers, models and unit tests.
/// </summary>
public static class LeaveCalculator
{
    /// <summary>
    /// Counts working days between two dates (inclusive). Saturdays and Sundays
    /// are excluded so a Friday-to-Monday leave consumes two days, not four.
    /// </summary>
    public static int BusinessDays(DateTime start, DateTime end)
    {
        if (end.Date < start.Date)
        {
            return 0;
        }

        var days = 0;
        for (var day = start.Date; day <= end.Date; day = day.AddDays(1))
        {
            if (day.DayOfWeek != DayOfWeek.Saturday && day.DayOfWeek != DayOfWeek.Sunday)
            {
                days++;
            }
        }

        return days;
    }

    /// <summary>True when two date ranges share at least one calendar day.</summary>
    public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        => startA.Date <= endB.Date && startB.Date <= endA.Date;

    /// <summary>Hours between two times of day, rounded to two decimals.</summary>
    public static decimal HoursBetween(TimeSpan from, TimeSpan to)
        => to <= from ? 0m : Math.Round((decimal)(to - from).TotalHours, 2);

    /// <summary>Friendly text for a time of day, e.g. "4:30 PM".</summary>
    public static string FormatTime(TimeSpan time)
        => DateTime.Today.Add(time).ToString("h:mm tt");
}
