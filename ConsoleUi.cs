using HabitTracker.Data;
using HabitTracker.Models;

namespace HabitTracker;

/// <summary>Small helpers for reading validated input and printing tables.</summary>
public static class ConsoleUi
{
    public static void Title(string text)
    {
        Console.WriteLine();
        Console.WriteLine($"--- {text} ---");
    }

    public static void Pause()
    {
        Console.WriteLine();
        Console.Write("Press Enter to continue...");
        Console.ReadLine();
    }

    public static string ReadRequired(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            string? text = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(text)) return text.Trim();
            Console.WriteLine("  A value is required.");
        }
    }

    /// <summary>Blank input returns null (or keeps the current value, handled by the caller).</summary>
    public static string? ReadOptional(string prompt)
    {
        Console.Write($"{prompt}: ");
        string? text = Console.ReadLine();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    public static long? ReadId(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (Enter to cancel): ");
            string? text = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (long.TryParse(text, out long id)) return id;
            Console.WriteLine("  Please type a number.");
        }
    }

    public static bool Confirm(string prompt)
    {
        Console.Write($"{prompt} (yes/no): ");
        return string.Equals(Console.ReadLine()?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
    }

    public static string ReadFrequency(string? current = null)
    {
        while (true)
        {
            string hint = current is null ? "daily/weekly" : $"daily/weekly, Enter keeps '{current}'";
            Console.Write($"Frequency ({hint}): ");
            string? text = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(text) && current is not null) return current;
            if (text is "daily" or "weekly") return text;
            Console.WriteLine("  Type 'daily' or 'weekly'.");
        }
    }

    /// <summary>Asks for a date in yyyy-MM-dd; Enter uses <paramref name="defaultDate"/>.</summary>
    public static DateOnly ReadDate(string prompt, DateOnly defaultDate)
    {
        while (true)
        {
            Console.Write($"{prompt} (yyyy-MM-dd, Enter = {DateText.ToDb(defaultDate)}): ");
            string? text = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(text)) return defaultDate;
            if (DateText.TryParse(text.Trim(), out DateOnly date)) return date;
            Console.WriteLine("  Use the format yyyy-MM-dd, for example 2026-11-28.");
        }
    }

    public static void PrintHabits(IReadOnlyList<Habit> habits)
    {
        if (habits.Count == 0)
        {
            Console.WriteLine("  (no habits)");
            return;
        }
        Console.WriteLine($"  {"ID",-4}{"Habit",-24}{"Freq",-8}{"Category",-12}{"Since",-12}{"Active",-7}");
        foreach (var h in habits)
        {
            Console.WriteLine($"  {h.Id,-4}{Trim(h.Name, 22),-24}{h.Frequency,-8}{Trim(h.CategoryName, 10),-12}" +
                              $"{DateText.ToDb(h.CreatedOn),-12}{(h.IsActive ? "yes" : "no"),-7}");
        }
    }

    public static void PrintCompletions(IReadOnlyList<Completion> completions, bool showHabit)
    {
        if (completions.Count == 0)
        {
            Console.WriteLine("  (no completions)");
            return;
        }
        foreach (var c in completions)
        {
            string habit = showHabit ? $"{Trim(c.HabitName, 24),-26}" : "";
            Console.WriteLine($"  {DateText.ToDb(c.CompletedOn)}  {c.CompletedOn.DayOfWeek,-10}{habit}{c.Notes}");
        }
    }

    public static string Trim(string text, int max) =>
        text.Length <= max ? text : text[..(max - 3)] + "...";
}
