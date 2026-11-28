using HabitTracker.Data;

namespace HabitTracker.Services;

/// <summary>
/// Calculations done in C# on the rows the database returned: streaks and completion rate.
/// (The database stores dates; C# decides what a "streak" means.)
/// </summary>
public static class StreakCalculator
{
    /// <summary>
    /// Daily habit: consecutive days. Weekly habit: consecutive weeks (Monday-based).
    /// The current streak is still alive if the latest period is the current one OR the one just before it.
    /// </summary>
    public static int CurrentStreak(IEnumerable<DateOnly> completedDates, string frequency, DateOnly today)
    {
        int step = StepDays(frequency);
        var periods = ToPeriods(completedDates, frequency);
        if (periods.Count == 0) return 0;

        DateOnly currentPeriod = PeriodOf(today, frequency);
        DateOnly cursor;
        if (periods.Contains(currentPeriod)) cursor = currentPeriod;
        else if (periods.Contains(currentPeriod.AddDays(-step))) cursor = currentPeriod.AddDays(-step);
        else return 0;

        int streak = 0;
        while (periods.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-step);
        }
        return streak;
    }

    /// <summary>Longest run of consecutive periods ever recorded.</summary>
    public static int LongestStreak(IEnumerable<DateOnly> completedDates, string frequency)
    {
        int step = StepDays(frequency);
        var ordered = ToPeriods(completedDates, frequency).OrderBy(d => d).ToList();
        if (ordered.Count == 0) return 0;

        int longest = 1, run = 1;
        for (int i = 1; i < ordered.Count; i++)
        {
            run = ordered[i].DayNumber - ordered[i - 1].DayNumber == step ? run + 1 : 1;
            longest = Math.Max(longest, run);
        }
        return longest;
    }

    /// <summary>
    /// Completion rate for a date range, 0.0 – 1.0. The range is trimmed so it never starts
    /// before the habit existed or ends in the future. Returns null if no period was possible.
    /// </summary>
    public static double? CompletionRate(int timesCompleted, string frequency,
        DateOnly createdOn, DateOnly start, DateOnly end, DateOnly today)
    {
        DateOnly from = start > createdOn ? start : createdOn;
        DateOnly to = end < today ? end : today;
        if (from > to) return null;

        int expected = frequency == "weekly"
            ? (DateText.WeekStart(to).DayNumber - DateText.WeekStart(from).DayNumber) / 7 + 1
            : to.DayNumber - from.DayNumber + 1;

        return Math.Min(1.0, (double)timesCompleted / expected);
    }

    // ---- helpers ----

    private static int StepDays(string frequency) => frequency == "weekly" ? 7 : 1;

    private static DateOnly PeriodOf(DateOnly date, string frequency) =>
        frequency == "weekly" ? DateText.WeekStart(date) : date;

    private static HashSet<DateOnly> ToPeriods(IEnumerable<DateOnly> dates, string frequency) =>
        dates.Select(d => PeriodOf(d, frequency)).ToHashSet();
}
