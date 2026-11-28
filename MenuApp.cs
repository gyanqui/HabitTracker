using HabitTracker.Data;
using HabitTracker.Models;
using HabitTracker.Services;
using static HabitTracker.ConsoleUi;

namespace HabitTracker;

/// <summary>The console menu. It repeats until the user chooses Exit.</summary>
public class MenuApp
{
    private readonly HabitRepository _repo;
    private readonly Database _db;

    public MenuApp(Database db)
    {
        _db = db;
        _repo = new HabitRepository(db);
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public void Run()
    {
        Console.WriteLine($"Database: {Path.GetFullPath(_db.FilePath)}");

        bool running = true;
        while (running)
        {
            ShowMenu();
            Console.Write("Choose an option: ");
            string? choice = Console.ReadLine()?.Trim();

            bool acted = true; // false when nothing was done, so we skip the "Press Enter" pause

            try
            {
                switch (choice)
                {
                    case "1":
                        acted = SubMenu("ADD",
                            ("Add category", AddCategory),
                            ("Add habit", AddHabit));
                        break;
                    case "2":
                        acted = SubMenu("VIEW HABITS",
                            ("List all habits", ListHabits),
                            ("Search habits", SearchHabits),
                            ("Pending habits today", ShowPending),
                            ("Habit history (join)", ShowHistory));
                        break;
                    case "3": MarkDone(); break;
                    case "4":
                        acted = SubMenu("CHANGE",
                            ("Edit habit", EditHabit),
                            ("Activate/deactivate habit", ToggleActive),
                            ("Edit completion notes", EditNotes));
                        break;
                    case "5":
                        acted = SubMenu("DELETE",
                            ("Delete habit", DeleteHabit),
                            ("Undo a completion", UndoCompletion),
                            ("Delete category", DeleteCategory));
                        break;
                    case "6": ShowCompletionsInRange(); break;
                    case "7": ShowStatsReport(); break;
                    case "8": LoadSampleData(); break;
                    case "0": running = false; acted = false; break;
                    default:
                        Console.WriteLine("Unknown option, try again.");
                        acted = false;
                        break;
                }
            }
            catch (Microsoft.Data.Sqlite.SqliteException ex)
            {
                Console.WriteLine($"Database error: {ex.Message}");
            }

            if (running && acted) Pause();
        }
        Console.WriteLine("Goodbye!");
    }

    /// <summary>
    /// Shows a small numbered list, runs the chosen action and returns true.
    /// Returns false if the user picks 0 (Back) or an invalid number.
    /// </summary>
    private static bool SubMenu(string title, params (string Label, Action Run)[] items)
    {
        Console.WriteLine();
        Console.WriteLine($"--- {title} ---");
        for (int i = 0; i < items.Length; i++)
            Console.WriteLine($"  {i + 1}  {items[i].Label}");
        Console.WriteLine("  0  Back");
        Console.Write("Choose an option: ");

        if (int.TryParse(Console.ReadLine()?.Trim(), out int n) && n >= 1 && n <= items.Length)
        {
            items[n - 1].Run();
            return true;
        }
        return false;
    }

    private static void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("=========== HABIT TRACKER ===========");
        Console.WriteLine("  1  Add (category / habit)");
        Console.WriteLine("  2  View habits (list / search / pending / history)");
        Console.WriteLine("  3  Mark habit done");
        Console.WriteLine("  4  Change (edit habit / activate / notes)");
        Console.WriteLine("  5  Delete (habit / completion / category)");
        Console.WriteLine("  6  Completions in a date range");
        Console.WriteLine("  7  Stats report");
        Console.WriteLine("  8  Load sample data");
        Console.WriteLine("  0  Exit");
    }

    // ---------------------------------------------------------------- pickers

    private long? PickCategory(string prompt)
    {
        var categories = _repo.GetCategories();
        if (categories.Count == 0)
        {
            Console.WriteLine("  (no categories yet - habit will have none; add one from menu 1 > Add category)");
            return null;
        }
        Console.WriteLine("  Categories: " + string.Join(", ", categories.Select(c => $"{c.Id}={c.Name}")));
        while (true)
        {
            string? text = ReadOptional($"{prompt} (Enter for none)");
            if (text is null) return null;
            if (long.TryParse(text, out long id) && categories.Any(c => c.Id == id)) return id;
            Console.WriteLine("  Pick one of the ids listed above.");
        }
    }

    private Habit? PickHabit(bool includeInactive = true)
    {
        var habits = _repo.GetHabits(includeInactive);
        if (habits.Count == 0)
        {
            Console.WriteLine("  No habits yet. Add one from menu 1 (or load sample data with option 8).");
            return null;
        }
        PrintHabits(habits);
        long? id = ReadId("Habit id");
        if (id is null) return null;
        var habit = _repo.GetHabit(id.Value);
        if (habit is null) Console.WriteLine("  No habit with that id.");
        return habit;
    }

    /// <summary>Lets the user pick "this week", "last 30 days" or a custom range.</summary>
    private (DateOnly Start, DateOnly End) ReadRange()
    {
        DateOnly today = Today;
        Console.WriteLine("  1) This week (Mon-today)   2) Last 30 days   3) Custom range");
        while (true)
        {
            Console.Write("  Range: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": return (DateText.WeekStart(today), today);
                case "2": return (today.AddDays(-29), today);
                case "3":
                    while (true)
                    {
                        DateOnly start = ReadDate("  Start date", today.AddDays(-29));
                        DateOnly end = ReadDate("  End date", today);
                        if (start <= end) return (start, end);
                        Console.WriteLine("  Start must be on or before end.");
                    }
                default:
                    Console.WriteLine("  Type 1, 2 or 3.");
                    break;
            }
        }
    }

    // ---------------------------------------------------------------- INSERT

    private void AddCategory()
    {
        Title("Add category");
        string name = ReadRequired("Category name");
        long? id = _repo.AddCategory(name);
        Console.WriteLine(id is null ? "That category already exists." : $"Category added (id {id}).");
    }

    private void AddHabit()
    {
        Title("Add habit");
        string name = ReadRequired("Habit name");
        string? description = ReadOptional("Description (optional)");
        string frequency = ReadFrequency();
        long? categoryId = PickCategory("Category id");
        long id = _repo.AddHabit(name, description, frequency, categoryId, Today);
        Console.WriteLine($"Habit added (id {id}).");
    }

    private void MarkDone()
    {
        Title("Mark habit done");
        var habit = PickHabit(includeInactive: false);
        if (habit is null) return;

        DateOnly date = ReadDate("Date completed", Today);
        string? notes = ReadOptional("Notes (optional)");

        if (_repo.AddCompletion(habit.Id, date, notes))
            Console.WriteLine($"Nice! '{habit.Name}' marked done on {DateText.ToDb(date)}.");
        else
            Console.WriteLine($"'{habit.Name}' is already marked done on {DateText.ToDb(date)}.");
    }

    // ---------------------------------------------------------------- UPDATE

    private void EditHabit()
    {
        Title("Edit habit");
        var habit = PickHabit();
        if (habit is null) return;

        Console.WriteLine("Press Enter to keep the current value.");
        string name = ReadOptional($"Name [{habit.Name}]") ?? habit.Name;
        string? description = ReadOptional($"Description [{habit.Description}]") ?? habit.Description;
        string frequency = ReadFrequency(habit.Frequency);
        long? categoryId = habit.CategoryId;
        if (Confirm("Change the category?"))
            categoryId = PickCategory("New category id");

        Console.WriteLine(_repo.UpdateHabit(habit.Id, name, description, frequency, categoryId)
            ? "Habit updated." : "Nothing was updated.");
    }

    private void ToggleActive()
    {
        Title("Activate / deactivate habit");
        var habit = PickHabit();
        if (habit is null) return;

        bool newState = !habit.IsActive;
        _repo.SetHabitActive(habit.Id, newState);
        Console.WriteLine($"'{habit.Name}' is now {(newState ? "active" : "inactive")}.");
    }

    private void EditNotes()
    {
        Title("Edit completion notes");
        var habit = PickHabit();
        if (habit is null) return;

        PrintCompletions(_repo.GetHistory(habit.Id), showHabit: false);
        DateOnly date = ReadDate("Date of the completion to edit", Today);
        string? notes = ReadOptional("New notes (blank clears them)");
        Console.WriteLine(_repo.UpdateCompletionNotes(habit.Id, date, notes)
            ? "Notes updated." : "No completion found on that date.");
    }

    // ---------------------------------------------------------------- DELETE

    private void DeleteHabit()
    {
        Title("Delete habit");
        var habit = PickHabit();
        if (habit is null) return;

        int count = _repo.GetHistory(habit.Id).Count;
        if (!Confirm($"Delete '{habit.Name}' and its {count} completion(s)?")) return;
        Console.WriteLine(_repo.DeleteHabit(habit.Id) ? "Habit deleted." : "Nothing was deleted.");
    }

    private void UndoCompletion()
    {
        Title("Undo a completion");
        var habit = PickHabit();
        if (habit is null) return;

        PrintCompletions(_repo.GetHistory(habit.Id), showHabit: false);
        DateOnly date = ReadDate("Date to undo", Today);
        Console.WriteLine(_repo.DeleteCompletion(habit.Id, date)
            ? "Completion removed." : "No completion found on that date.");
    }

    private void DeleteCategory()
    {
        Title("Delete category");
        var categories = _repo.GetCategories();
        if (categories.Count == 0) { Console.WriteLine("  No categories."); return; }
        Console.WriteLine("  Categories: " + string.Join(", ", categories.Select(c => $"{c.Id}={c.Name}")));
        long? id = ReadId("Category id");
        if (id is null) return;
        Console.WriteLine(_repo.DeleteCategory(id.Value)
            ? "Category deleted (its habits now have no category)." : "No category with that id.");
    }

    // ---------------------------------------------------------------- SELECT

    private void ListHabits()
    {
        Title("All habits");
        PrintHabits(_repo.GetHabits(includeInactive: true));
    }

    private void SearchHabits()
    {
        Title("Search habits");
        string text = ReadRequired("Search by habit or category name");
        PrintHabits(_repo.SearchHabits(text));
    }

    private void ShowPending()
    {
        DateOnly today = Today;
        Title($"Pending habits - {today:dddd yyyy-MM-dd}");
        var pending = _repo.GetPendingHabits(today);
        if (pending.Count == 0)
            Console.WriteLine("  All done - nothing pending!");
        else
            PrintHabits(pending);
    }

    private void ShowHistory()
    {
        Title("Habit history (Habits JOIN Completions)");
        var habit = PickHabit();
        if (habit is null) return;

        var history = _repo.GetHistory(habit.Id);
        var dates = history.Select(c => c.CompletedOn).ToList();
        Console.WriteLine($"  {habit.Name}  [{habit.Frequency}, category: {habit.CategoryName}]");
        Console.WriteLine($"  Completed {history.Count} time(s). Current streak: " +
                          $"{StreakCalculator.CurrentStreak(dates, habit.Frequency, Today)}, " +
                          $"longest: {StreakCalculator.LongestStreak(dates, habit.Frequency)} " +
                          $"({(habit.Frequency == "weekly" ? "weeks" : "days")})");
        PrintCompletions(history, showHabit: false);
    }

    private void ShowCompletionsInRange()
    {
        Title("Completions in a date range");
        var (start, end) = ReadRange();
        Console.WriteLine($"  {DateText.ToDb(start)} to {DateText.ToDb(end)}");
        PrintCompletions(_repo.GetCompletionsBetween(start, end), showHabit: true);
    }

    // ---------------------------------------------------------------- REPORT (aggregates)

    private void ShowStatsReport()
    {
        Title("Stats report");
        var (start, end) = ReadRange();
        DateOnly today = Today;
        Console.WriteLine($"  Period: {DateText.ToDb(start)} to {DateText.ToDb(end)}");

        var overall = _repo.GetOverallSummary(start, end);
        Console.WriteLine();
        Console.WriteLine($"  Active habits: {overall.HabitCount}   Total completions (SUM): {overall.TotalCompletions}   " +
                          $"Average per habit (AVG): {overall.AvgCompletionsPerHabit:F1}");

        Console.WriteLine();
        Console.WriteLine($"  {"Habit",-22}{"Done",-6}{"Rate",-7}{"Per wk",-8}{"First",-12}{"Last",-12}{"Streak",-7}{"Best",-5}");
        foreach (var s in _repo.GetHabitStats(start, end))
        {
            var allDates = _repo.GetCompletionDates(s.HabitId);
            double? rate = StreakCalculator.CompletionRate(s.TimesCompleted, s.Frequency, s.CreatedOn, start, end, today);

            DateOnly from = start > s.CreatedOn ? start : s.CreatedOn;
            DateOnly to = end < today ? end : today;
            double perWeek = from <= to ? s.TimesCompleted * 7.0 / (to.DayNumber - from.DayNumber + 1) : 0;

            Console.WriteLine(
                $"  {Trim(s.HabitName, 20),-22}{s.TimesCompleted,-6}" +
                $"{(rate is null ? "n/a" : rate.Value.ToString("P0")),-7}{perWeek,-8:F1}" +
                $"{(s.FirstCompletion is null ? "-" : DateText.ToDb(s.FirstCompletion.Value)),-12}" +
                $"{(s.LastCompletion is null ? "-" : DateText.ToDb(s.LastCompletion.Value)),-12}" +
                $"{StreakCalculator.CurrentStreak(allDates, s.Frequency, today),-7}" +
                $"{StreakCalculator.LongestStreak(allDates, s.Frequency),-5}");
        }
        Console.WriteLine("  (Streak/Best are days for daily habits and weeks for weekly habits.)");

        Console.WriteLine();
        Console.WriteLine("  By category:");
        foreach (var c in _repo.GetCategorySummary(start, end))
            Console.WriteLine($"    {c.CategoryName,-12} habits: {c.HabitCount,-3} completions: {c.TotalCompletions}");
    }

    // ---------------------------------------------------------------- sample data

    private void LoadSampleData()
    {
        Title("Load sample data");
        Console.WriteLine(SampleData.Load(_repo, Today)
            ? "Sample data loaded: 3 categories, 6 habits, about 45 days of history."
            : "Sample data is only loaded into an empty database (delete habits.db to start fresh).");
    }
}