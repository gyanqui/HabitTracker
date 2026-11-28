# Overview

As a software engineer I want to be comfortable with the layer that almost every real application depends on: a relational database. Habit Tracker is a console application written in C# that stores all of its data in a SQLite database and talks to it with SQL. It grew out of a previous repository C# task manager I built, keeping the same menu-driven style but replacing in-memory storage with a real database, so the data survives after the program closes.

The program does more than run SQL commands. It **builds parameterized SQL statements from what the user types, submits them to the database, reads the rows that come back into C# objects, and then uses those results**, for example to calculate streaks and completion rates. User input is never pasted into a SQL string; it always goes through parameters (`@name`, `@id`, `@date`), which protects against SQL injection.

**What you can do with it**

- Create categories (Health, Study, Home...) and habits that repeat **daily** or **weekly**.
- Mark a habit as done on any date (a habit can only be completed once per day).
- Edit habits, deactivate them, edit notes, undo a completion, or delete a habit.
- See which habits are still pending today, search habits, and view the full history of a habit.
- List every completion inside a date range (this week, last 30 days, or custom dates).
- Get a stats report: completions per habit, completion rate, average per week, first and last completion, current streak and best streak, plus totals per category.

**How to use it**

1. Install the [.NET SDK](https://dotnet.microsoft.com/download).
2. In a terminal, go to the project folder and run:

```bash
dotnet restore
dotnet run
```

3. The first run creates `habits.db` next to the project and builds the tables automatically.
4. Pick an option from the menu by typing its number:

```
  1  Add (category / habit)
  2  View habits (list / search / pending / history)
  3  Mark habit done
  4  Change (edit habit / activate / notes)
  5  Delete (habit / completion / category)
  6  Completions in a date range
  7  Stats report
  8  Load sample data
  0  Exit
```

Options 1, 2, 4 and 5 open a small submenu with `0  Back`. A good first run is option **8** (loads 6 habits and about 45 days of history), then options **2**, **6** and **7**. Delete `habits.db` to start from an empty database.

My purpose for writing this software was to practice designing a relational schema, writing SQL for every kind of operation (insert, update, delete, select, joins, aggregates and date filtering), and connecting that SQL to a real program.

<<<<<<< HEAD
{Replace the link below with your video: a 4-5 minute demo of the software running, a walkthrough of the code, and how the relational database was created.}

=======
>>>>>>> a0c9d73 (Updates)
[Software Demo Video](https://youtu.be/LHYaUnpeuao)

# Relational Database

The program uses **SQLite**, a relational database engine that keeps the whole database in a single file (`habits.db`) and needs no separate server. Data is organized into tables made of rows and columns, and tables are related to each other through keys. SQL is used to create the tables and to insert, update, delete and query the data. SQLite is accessed from C# through the `Microsoft.Data.Sqlite` library.

Design decisions:

- **Primary keys** (`id`, auto-incremented) identify every row. Ids are never reused or renumbered, so relationships between tables stay correct even after rows are deleted.
- **Foreign keys** connect the tables, and foreign key enforcement is turned on for every connection (`PRAGMA foreign_keys = ON`).
- **Dates** are stored as text in ISO format (`yyyy-MM-dd`), which sorts correctly and works with `BETWEEN` range filters.
- **Constraints** keep the data valid: category names are unique, frequency must be `daily` or `weekly`, and a habit can be completed only once per day.

### Tables

```
Categories 1 ──────< Habits 1 ──────< Completions
```

One category has many habits, and one habit has many completions.

**Categories**

| Column | Type    | Notes                       |
| ------ | ------- | --------------------------- |
| `id`   | INTEGER | Primary key, auto-increment |
| `name` | TEXT    | Required, unique            |

**Habits**

| Column        | Type    | Notes                                                                                        |
| ------------- | ------- | -------------------------------------------------------------------------------------------- |
| `id`          | INTEGER | Primary key, auto-increment                                                                  |
| `name`        | TEXT    | Required                                                                                     |
| `description` | TEXT    | Optional                                                                                     |
| `frequency`   | TEXT    | `'daily'` or `'weekly'` (CHECK constraint), default `'daily'`                                |
| `category_id` | INTEGER | Foreign key to `Categories(id)`, `ON DELETE SET NULL` (deleting a category keeps its habits) |
| `created_on`  | TEXT    | Date the habit was created (`yyyy-MM-dd`)                                                    |
| `is_active`   | INTEGER | 1 = active, 0 = inactive                                                                     |

**Completions**

| Column         | Type    | Notes                                                                                       |
| -------------- | ------- | ------------------------------------------------------------------------------------------- |
| `id`           | INTEGER | Primary key, auto-increment                                                                 |
| `habit_id`     | INTEGER | Foreign key to `Habits(id)`, `ON DELETE CASCADE` (deleting a habit deletes its completions) |
| `completed_on` | TEXT    | Date the habit was done (`yyyy-MM-dd`)                                                      |
| `notes`        | TEXT    | Optional                                                                                    |
|                |         | `UNIQUE (habit_id, completed_on)`: a habit can be completed only once per day               |

### SQL used by the program

| Operation  | Where it is used                               | SQL features                                                          |
| ---------- | ---------------------------------------------- | --------------------------------------------------------------------- |
| Create     | On start-up                                    | `CREATE TABLE IF NOT EXISTS`, primary/foreign keys, `CHECK`, `UNIQUE` |
| Insert     | Add category, add habit, mark done             | `INSERT INTO ... VALUES (@param)`                                     |
| Modify     | Edit habit, activate/deactivate, edit notes    | `UPDATE ... SET ... WHERE`                                            |
| Delete     | Delete habit, undo completion, delete category | `DELETE FROM ... WHERE`, cascade                                      |
| Retrieve   | List, search, pending today                    | `SELECT`, `WHERE`, `LIKE`, `NOT EXISTS`                               |
| Join       | Habit lists, habit history                     | `Habits LEFT JOIN Categories`, `Completions JOIN Habits`              |
| Aggregates | Stats report                                   | `COUNT`, `MIN`, `MAX`, `SUM`, `AVG` with `GROUP BY`                   |
| Date range | Completions in a range, stats report           | `completed_on BETWEEN @start AND @end`                                |

All SQL statements are kept in one file, `Data/Sql.cs`, and executed by `Data/HabitRepository.cs`.

# Development Environment

- **Language:** C# on .NET 10, as a console application.
- **Database:** SQLite, stored in the file `habits.db`.
- **Library:** `Microsoft.Data.Sqlite` (NuGet package) for connections, parameterized commands and reading results.
- **Editor:** Visual Studio Code with the C# extension, running on macOS.
- **Tools:** the `dotnet` command line (`dotnet restore`, `dotnet run`) and DB Browser for SQLite to inspect the database and try queries.

Project structure:

```
HabitTracker/
├── Program.cs               Entry point: creates the database, starts the menu
├── MenuApp.cs               Console menu and submenus
├── ConsoleUi.cs             Input validation and table printing helpers
├── Data/
│   ├── Database.cs          Creates habits.db, opens connections, date helpers
│   ├── Sql.cs               Every SQL statement used by the program
│   └── HabitRepository.cs   Builds parameterized commands, runs them, reads results
├── Models/Models.cs         C# objects for the rows (Habit, Completion, ...)
└── Services/
    ├── StreakCalculator.cs  Streaks and completion rate calculated in C#
    └── SampleData.cs        Demo data loader
```

# Useful Websites

- [SQLite Official Site](https://www.sqlite.org/index.html)
- [Wikipedia: Relational Database](https://en.wikipedia.org/wiki/Relational_database)
- [Wikipedia: SQL](https://en.wikipedia.org/wiki/SQL)
- [Oracle: What Is a Relational Database?](https://www.oracle.com/database/what-is-a-relational-database/)
- [Microsoft Docs: Microsoft.Data.Sqlite Overview](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/)
- [Microsoft Docs: Microsoft.Data.Sqlite Parameters](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/parameters)
- [SQLite Date and Time Functions](https://www.sqlite.org/lang_datefunc.html)

# Future Work

- Let a habit repeat on chosen weekdays (for example Monday, Wednesday, Friday) instead of only daily or weekly.
- Export the stats report to a CSV file.
- Add a reminders table and show the habits due today when the program starts.
