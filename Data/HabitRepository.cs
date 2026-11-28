using HabitTracker.Models;
using Microsoft.Data.Sqlite;

namespace HabitTracker.Data;

/// <summary>
/// All database access. Each method builds a parameterized SQL command from the values
/// it is given, submits it, reads the result (SqliteDataReader) and turns rows into C# objects.
/// </summary>
public class HabitRepository
{
    private const int SqliteConstraint = 19; // SQLITE_CONSTRAINT (UNIQUE, CHECK, FOREIGN KEY ...)

    private readonly Database _db;

    public HabitRepository(Database db) => _db = db;

    // ------------------------------------------------------------------ helpers

    private static SqliteCommand Build(SqliteConnection connection, string sql,
        params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    private static string? NullIfBlank(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static Habit ReadHabit(SqliteDataReader r) => new(
        Id: r.GetInt64(0),
        Name: r.GetString(1),
        Description: r.IsDBNull(2) ? null : r.GetString(2),
        Frequency: r.GetString(3),
        CategoryId: r.IsDBNull(4) ? null : r.GetInt64(4),
        CategoryName: r.GetString(5),
        CreatedOn: DateText.FromDb(r.GetString(6)),
        IsActive: r.GetInt64(7) == 1);

    private static Completion ReadCompletion(SqliteDataReader r) => new(
        Id: r.GetInt64(0),
        HabitId: r.GetInt64(1),
        HabitName: r.GetString(2),
        CompletedOn: DateText.FromDb(r.GetString(3)),
        Notes: r.IsDBNull(4) ? null : r.GetString(4));

    private List<Habit> QueryHabits(string sql, params (string, object?)[] parameters)
    {
        var result = new List<Habit>();
        using var connection = _db.Open();
        using var command = Build(connection, sql, parameters);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(ReadHabit(reader));
        return result;
    }

    // ------------------------------------------------------------------ INSERT

    /// <summary>Adds a category. Returns its new id, or null if the name already exists.</summary>
    public long? AddCategory(string name)
    {
        try
        {
            using var connection = _db.Open();
            using var command = Build(connection, Sql.InsertCategory, ("@name", name.Trim()));
            return Convert.ToInt64(command.ExecuteScalar());
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == SqliteConstraint)
        {
            return null;
        }
    }

    public long AddHabit(string name, string? description, string frequency,
        long? categoryId, DateOnly createdOn)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.InsertHabit,
            ("@name", name.Trim()),
            ("@description", NullIfBlank(description)),
            ("@frequency", frequency),
            ("@categoryId", categoryId),
            ("@createdOn", DateText.ToDb(createdOn)));
        return Convert.ToInt64(command.ExecuteScalar());
    }

    /// <summary>Logs a completion. Returns false if that habit is already done on that date.</summary>
    public bool AddCompletion(long habitId, DateOnly date, string? notes)
    {
        try
        {
            using var connection = _db.Open();
            using var command = Build(connection, Sql.InsertCompletion,
                ("@habitId", habitId),
                ("@date", DateText.ToDb(date)),
                ("@notes", NullIfBlank(notes)));
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == SqliteConstraint)
        {
            return false; // UNIQUE(habit_id, completed_on) or the habit does not exist
        }
    }

    // ------------------------------------------------------------------ UPDATE

    public bool UpdateHabit(long id, string name, string? description, string frequency, long? categoryId)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.UpdateHabit,
            ("@id", id),
            ("@name", name.Trim()),
            ("@description", NullIfBlank(description)),
            ("@frequency", frequency),
            ("@categoryId", categoryId));
        return command.ExecuteNonQuery() == 1;
    }

    public bool SetHabitActive(long id, bool active)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SetHabitActive,
            ("@id", id), ("@active", active ? 1 : 0));
        return command.ExecuteNonQuery() == 1;
    }

    public bool UpdateCompletionNotes(long habitId, DateOnly date, string? notes)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.UpdateCompletionNotes,
            ("@habitId", habitId), ("@date", DateText.ToDb(date)), ("@notes", NullIfBlank(notes)));
        return command.ExecuteNonQuery() == 1;
    }

    // ------------------------------------------------------------------ DELETE

    /// <summary>Deletes a habit; its completions go with it (ON DELETE CASCADE).</summary>
    public bool DeleteHabit(long id)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.DeleteHabit, ("@id", id));
        return command.ExecuteNonQuery() == 1;
    }

    public bool DeleteCompletion(long habitId, DateOnly date)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.DeleteCompletion,
            ("@habitId", habitId), ("@date", DateText.ToDb(date)));
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>Deletes a category; habits that used it keep existing with no category.</summary>
    public bool DeleteCategory(long id)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.DeleteCategory, ("@id", id));
        return command.ExecuteNonQuery() == 1;
    }

    // ------------------------------------------------------------------ SELECT

    public List<Category> GetCategories()
    {
        var result = new List<Category>();
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectCategories);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(new Category(reader.GetInt64(0), reader.GetString(1)));
        return result;
    }

    public List<Habit> GetHabits(bool includeInactive) =>
        QueryHabits(Sql.SelectHabits, ("@includeInactive", includeInactive ? 1 : 0));

    public Habit? GetHabit(long id) =>
        QueryHabits(Sql.SelectHabitById, ("@id", id)).FirstOrDefault();

    public List<Habit> SearchHabits(string text) =>
        QueryHabits(Sql.SearchHabits, ("@term", $"%{text.Trim()}%"));

    public List<Habit> GetPendingHabits(DateOnly today) =>
        QueryHabits(Sql.SelectPendingHabits,
            ("@today", DateText.ToDb(today)),
            ("@weekStart", DateText.ToDb(DateText.WeekStart(today))));

    /// <summary>Completion history of one habit (JOIN Habits + Completions), newest first.</summary>
    public List<Completion> GetHistory(long habitId)
    {
        var result = new List<Completion>();
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectHistory, ("@habitId", habitId));
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(ReadCompletion(reader));
        return result;
    }

    /// <summary>Dates a habit was completed, oldest first (feeds the streak calculator).</summary>
    public List<DateOnly> GetCompletionDates(long habitId)
    {
        var result = new List<DateOnly>();
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectCompletionDates, ("@habitId", habitId));
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(DateText.FromDb(reader.GetString(0)));
        return result;
    }

    /// <summary>DATE RANGE FILTER: all completions between two dates (inclusive).</summary>
    public List<Completion> GetCompletionsBetween(DateOnly start, DateOnly end)
    {
        var result = new List<Completion>();
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectCompletionsBetween,
            ("@start", DateText.ToDb(start)), ("@end", DateText.ToDb(end)));
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(ReadCompletion(reader));
        return result;
    }

    // ------------------------------------------------------------------ AGGREGATES

    /// <summary>COUNT / MIN / MAX per habit inside a date range (GROUP BY habit).</summary>
    public List<HabitStats> GetHabitStats(DateOnly start, DateOnly end)
    {
        var result = new List<HabitStats>();
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectHabitStats,
            ("@start", DateText.ToDb(start)), ("@end", DateText.ToDb(end)));
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new HabitStats(
                HabitId: reader.GetInt64(0),
                HabitName: reader.GetString(1),
                CategoryName: reader.GetString(2),
                Frequency: reader.GetString(3),
                CreatedOn: DateText.FromDb(reader.GetString(4)),
                TimesCompleted: Convert.ToInt32(reader.GetInt64(5)),
                FirstCompletion: reader.IsDBNull(6) ? null : DateText.FromDb(reader.GetString(6)),
                LastCompletion: reader.IsDBNull(7) ? null : DateText.FromDb(reader.GetString(7))));
        }
        return result;
    }

    /// <summary>COUNT per category inside a date range (GROUP BY category).</summary>
    public List<CategorySummary> GetCategorySummary(DateOnly start, DateOnly end)
    {
        var result = new List<CategorySummary>();
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectCategorySummary,
            ("@start", DateText.ToDb(start)), ("@end", DateText.ToDb(end)));
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new CategorySummary(
                reader.GetString(0),
                Convert.ToInt32(reader.GetInt64(1)),
                Convert.ToInt32(reader.GetInt64(2))));
        }
        return result;
    }

    /// <summary>COUNT / SUM / AVG over per-habit totals inside a date range.</summary>
    public OverallSummary GetOverallSummary(DateOnly start, DateOnly end)
    {
        using var connection = _db.Open();
        using var command = Build(connection, Sql.SelectOverallSummary,
            ("@start", DateText.ToDb(start)), ("@end", DateText.ToDb(end)));
        using var reader = command.ExecuteReader();
        reader.Read();
        return new OverallSummary(
            Convert.ToInt32(reader.GetInt64(0)),
            Convert.ToInt32(reader.GetValue(1)),
            Convert.ToDouble(reader.GetValue(2)));
    }
}
