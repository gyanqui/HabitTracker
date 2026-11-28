namespace HabitTracker.Data;

/// <summary>
/// Every SQL statement the program uses lives here as a constant, so it is easy to
/// read, test and explain. Values are NEVER concatenated into these strings: user
/// input is always passed through parameters (@name, @id, @date ...), which protects
/// against SQL injection.
/// </summary>
public static class Sql
{
    // ---------- Schema ----------
    public const string CreateSchema = @"
CREATE TABLE IF NOT EXISTS Categories (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS Habits (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL,
    description TEXT,
    frequency   TEXT NOT NULL DEFAULT 'daily' CHECK (frequency IN ('daily', 'weekly')),
    category_id INTEGER REFERENCES Categories(id) ON DELETE SET NULL,
    created_on  TEXT NOT NULL,
    is_active   INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Completions (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    habit_id     INTEGER NOT NULL REFERENCES Habits(id) ON DELETE CASCADE,
    completed_on TEXT NOT NULL,
    notes        TEXT,
    UNIQUE (habit_id, completed_on)
);";

    // ---------- INSERT ----------
    public const string InsertCategory =
        "INSERT INTO Categories (name) VALUES (@name); SELECT last_insert_rowid();";

    public const string InsertHabit = @"
INSERT INTO Habits (name, description, frequency, category_id, created_on, is_active)
VALUES (@name, @description, @frequency, @categoryId, @createdOn, 1);
SELECT last_insert_rowid();";

    public const string InsertCompletion =
        "INSERT INTO Completions (habit_id, completed_on, notes) VALUES (@habitId, @date, @notes);";

    // ---------- UPDATE ----------
    public const string UpdateHabit = @"
UPDATE Habits
SET name = @name, description = @description, frequency = @frequency, category_id = @categoryId
WHERE id = @id;";

    public const string SetHabitActive =
        "UPDATE Habits SET is_active = @active WHERE id = @id;";

    public const string UpdateCompletionNotes =
        "UPDATE Completions SET notes = @notes WHERE habit_id = @habitId AND completed_on = @date;";

    // ---------- DELETE ----------
    public const string DeleteHabit = "DELETE FROM Habits WHERE id = @id;";

    public const string DeleteCompletion =
        "DELETE FROM Completions WHERE habit_id = @habitId AND completed_on = @date;";

    public const string DeleteCategory = "DELETE FROM Categories WHERE id = @id;";

    // ---------- SELECT (retrieve) ----------
    public const string SelectCategories = "SELECT id, name FROM Categories ORDER BY id;";

    // JOIN: Habits LEFT JOIN Categories
    public const string SelectHabits = @"
SELECT h.id, h.name, h.description, h.frequency, h.category_id,
       COALESCE(c.name, '(none)') AS category_name, h.created_on, h.is_active
FROM Habits h
LEFT JOIN Categories c ON c.id = h.category_id
WHERE (@includeInactive = 1 OR h.is_active = 1)
ORDER BY h.id;";

    public const string SelectHabitById = @"
SELECT h.id, h.name, h.description, h.frequency, h.category_id,
       COALESCE(c.name, '(none)') AS category_name, h.created_on, h.is_active
FROM Habits h
LEFT JOIN Categories c ON c.id = h.category_id
WHERE h.id = @id;";

    public const string SearchHabits = @"
SELECT h.id, h.name, h.description, h.frequency, h.category_id,
       COALESCE(c.name, '(none)') AS category_name, h.created_on, h.is_active
FROM Habits h
LEFT JOIN Categories c ON c.id = h.category_id
WHERE h.name LIKE @term OR c.name LIKE @term
ORDER BY h.id;";

    // Pending = active habits with NO completion in the current period.
    // Daily habits: period is today. Weekly habits: period is Monday..today.
    public const string SelectPendingHabits = @"
SELECT h.id, h.name, h.description, h.frequency, h.category_id,
       COALESCE(c.name, '(none)') AS category_name, h.created_on, h.is_active
FROM Habits h
LEFT JOIN Categories c ON c.id = h.category_id
WHERE h.is_active = 1
  AND NOT EXISTS (
      SELECT 1 FROM Completions x
      WHERE x.habit_id = h.id
        AND x.completed_on BETWEEN CASE h.frequency WHEN 'weekly' THEN @weekStart ELSE @today END
                               AND @today)
ORDER BY h.id;";

    // JOIN: Habits JOIN Completions (history of one habit)
    public const string SelectHistory = @"
SELECT x.id, x.habit_id, h.name, x.completed_on, x.notes
FROM Completions x
JOIN Habits h ON h.id = x.habit_id
WHERE x.habit_id = @habitId
ORDER BY x.completed_on DESC;";

    // Used by the streak calculator (dates only, oldest first)
    public const string SelectCompletionDates =
        "SELECT completed_on FROM Completions WHERE habit_id = @habitId ORDER BY completed_on;";

    // DATE RANGE FILTER: every completion between two dates
    public const string SelectCompletionsBetween = @"
SELECT x.id, x.habit_id, h.name, x.completed_on, x.notes
FROM Completions x
JOIN Habits h ON h.id = x.habit_id
WHERE x.completed_on BETWEEN @start AND @end
ORDER BY x.completed_on, h.name;";

    // ---------- AGGREGATES ----------
    // COUNT, MIN, MAX with GROUP BY, filtered to a date range.
    // LEFT JOIN keeps habits that have zero completions in the range (COUNT = 0).
    public const string SelectHabitStats = @"
SELECT h.id, h.name, COALESCE(c.name, '(none)') AS category_name, h.frequency, h.created_on,
       COUNT(x.id)          AS times_completed,
       MIN(x.completed_on)  AS first_completion,
       MAX(x.completed_on)  AS last_completion
FROM Habits h
LEFT JOIN Categories  c ON c.id = h.category_id
LEFT JOIN Completions x ON x.habit_id = h.id AND x.completed_on BETWEEN @start AND @end
WHERE h.is_active = 1
GROUP BY h.id, h.name, c.name, h.frequency, h.created_on
ORDER BY times_completed DESC, h.name;";

    // COUNT and SUM with GROUP BY category
    public const string SelectCategorySummary = @"
SELECT COALESCE(c.name, '(none)') AS category_name,
       COUNT(DISTINCT h.id) AS habit_count,
       COUNT(x.id)          AS total_completions
FROM Habits h
LEFT JOIN Categories  c ON c.id = h.category_id
LEFT JOIN Completions x ON x.habit_id = h.id AND x.completed_on BETWEEN @start AND @end
WHERE h.is_active = 1
GROUP BY c.name
ORDER BY total_completions DESC, category_name;";

    // COUNT, SUM, AVG over a sub-query of per-habit counts
    public const string SelectOverallSummary = @"
SELECT COUNT(*)                    AS habit_count,
       COALESCE(SUM(times), 0)     AS total_completions,
       COALESCE(AVG(times), 0.0)   AS avg_per_habit
FROM (
    SELECT h.id, COUNT(x.id) AS times
    FROM Habits h
    LEFT JOIN Completions x ON x.habit_id = h.id AND x.completed_on BETWEEN @start AND @end
    WHERE h.is_active = 1
    GROUP BY h.id
);";
}