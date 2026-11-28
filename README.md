# Overview

**Habit Tracker** is a console application written in C# that stores everything in a **SQLite relational database** (`habits.db`). It is the SQL Relational Databases module (Module 2) of CSE 310 and builds on my previous C# Task Manager project: the same menu-driven structure, but the domain is now recurring habits and the data lives in a database instead of in memory.

The program does more than run SQL. It **builds parameterized SQL commands from user input, submits them, reads the rows that come back into C# objects, and uses those results** (for example to calculate streaks and completion rates).

**Database design**

| Table | Columns |
|---|---|
| `Categories` | `id` (PK), `name` (UNIQUE) |
| `Habits` | `id` (PK), `name`, `description`, `frequency` ('daily'/'weekly'), `category_id` (FK → Categories, ON DELETE SET NULL), `created_on`, `is_active` |
| `Completions` | `id` (PK), `habit_id` (FK → Habits, ON DELETE CASCADE), `completed_on`, `notes`, `UNIQUE(habit_id, completed_on)` |

**Module requirements and where they are met**

| Requirement | Menu option | Where in the code |
|---|---|---|
| Create database + tables | automatic on start | `Database.Initialize()`, `Sql.CreateSchema` |
| Insert | 1 Add category, 2 Add habit, 8 Mark done | `Sql.InsertCategory/InsertHabit/InsertCompletion` |
| Modify | 5 Edit habit, 6 Activate/deactivate, 10 Edit notes | `Sql.UpdateHabit/SetHabitActive/UpdateCompletionNotes` |
| Delete | 7 Delete habit, 9 Undo completion, 16 Delete category | `Sql.DeleteHabit/DeleteCompletion/DeleteCategory` |
| Retrieve / query | 3 List, 4 Search, 11 Pending today | `Sql.SelectHabits/SearchHabits/SelectPendingHabits` |
| Software builds SQL, runs it, uses results | all | `HabitRepository` (parameters + `SqliteDataReader`), `StreakCalculator` |
| **Additional: JOIN** | 12 Habit history; every habit list | `Habits LEFT JOIN Categories`, `Completions JOIN Habits` |
| **Additional: Aggregates** | 14 Stats report | `COUNT`, `MIN`, `MAX`, `SUM`, `AVG` with `GROUP BY` |
| **Additional: Date range** | 13 Completions in range, 14 Stats report | `completed_on BETWEEN @start AND @end` |

I completed all three additional requirements (only one was required).

[Software Demo Video](http://youtube.link.goes.here)

# Development Environment

* Language: C# (.NET 8, console application)
* Database: SQLite, accessed through the `Microsoft.Data.Sqlite` NuGet package
* Editor: Visual Studio Code (with the C# Dev Kit extension)
* Optional tool: DB Browser for SQLite, used to inspect `habits.db` and test queries

**How to run**

```bash
cd HabitTracker
dotnet restore
dotnet run
```

On the first run `habits.db` is created next to the project. Choose menu option **15** to load sample data (3 categories, 6 habits, about 45 days of history), then try options 11–14. Delete `habits.db` to start fresh.

# Useful Websites

* [SQLite documentation](https://www.sqlite.org/docs.html)
* [SQLite date and time functions](https://www.sqlite.org/lang_datefunc.html)
* [Microsoft.Data.Sqlite overview](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/)
* [Microsoft.Data.Sqlite: parameters](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/parameters)
* [Wikipedia: Relational database](https://en.wikipedia.org/wiki/Relational_database)
* [Wikipedia: SQL](https://en.wikipedia.org/wiki/SQL)

# Future Work

* Let the user pick which weekdays a habit repeats on (instead of only daily/weekly).
* Export reports to a CSV file.
* Add a `Reminders` table and a "habits due today" notice when the program starts.
* Add automated tests for `StreakCalculator` and the repository using an in-memory SQLite database.
