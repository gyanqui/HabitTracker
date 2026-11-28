namespace HabitTracker.Models;

/// <summary>A row from the Categories table.</summary>
public record Category(long Id, string Name);

/// <summary>
/// A habit joined with its category name (Habits LEFT JOIN Categories).
/// Frequency is "daily" or "weekly".
/// </summary>
public record Habit(
    long Id,
    string Name,
    string? Description,
    string Frequency,
    long? CategoryId,
    string CategoryName,
    DateOnly CreatedOn,
    bool IsActive);

/// <summary>A row from Completions, joined with its habit name.</summary>
public record Completion(
    long Id,
    long HabitId,
    string HabitName,
    DateOnly CompletedOn,
    string? Notes);

/// <summary>One row of the per-habit aggregate report (COUNT / MIN / MAX with GROUP BY).</summary>
public record HabitStats(
    long HabitId,
    string HabitName,
    string CategoryName,
    string Frequency,
    DateOnly CreatedOn,
    int TimesCompleted,
    DateOnly? FirstCompletion,
    DateOnly? LastCompletion);

/// <summary>One row of the per-category aggregate report (COUNT / SUM with GROUP BY).</summary>
public record CategorySummary(
    string CategoryName,
    int HabitCount,
    int TotalCompletions);

/// <summary>Overall totals (COUNT / SUM / AVG over a sub-query).</summary>
public record OverallSummary(
    int HabitCount,
    int TotalCompletions,
    double AvgCompletionsPerHabit);
