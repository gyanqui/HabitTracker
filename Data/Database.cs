using System.Globalization;
using Microsoft.Data.Sqlite;

namespace HabitTracker.Data;

/// <summary>Creates the SQLite database file and hands out open connections.</summary>
public class Database
{
    private readonly string _connectionString;

    public string FilePath { get; }

    public Database(string filePath)
    {
        FilePath = filePath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            ForeignKeys = true   // SQLite ignores FOREIGN KEY rules unless this is on
        }.ToString();
    }

    /// <summary>Opens a connection and makes sure foreign keys are enforced.</summary>
    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    /// <summary>Creates habits.db (if missing) and all three tables (if missing).</summary>
    public void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = Sql.CreateSchema;
        command.ExecuteNonQuery();
    }
}

/// <summary>
/// SQLite has no real date type, so dates are stored as TEXT in ISO format (yyyy-MM-dd).
/// That format sorts correctly and works with BETWEEN.
/// </summary>
public static class DateText
{
    public const string Format = "yyyy-MM-dd";

    public static string ToDb(DateOnly date) =>
        date.ToString(Format, CultureInfo.InvariantCulture);

    public static DateOnly FromDb(string text) =>
        DateOnly.ParseExact(text, Format, CultureInfo.InvariantCulture);

    public static bool TryParse(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>The Monday of the week containing <paramref name="date"/>.</summary>
    public static DateOnly WeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
