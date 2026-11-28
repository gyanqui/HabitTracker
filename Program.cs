using HabitTracker;
using HabitTracker.Data;

// Entry point: create the database (and tables) if needed, then run the menu loop.
var database = new Database("habits.db");
database.Initialize();

new MenuApp(database).Run();
