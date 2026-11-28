using HabitTracker.Data;

namespace HabitTracker.Services;

/// <summary>Fills an empty database with demo data so reports and streaks have something to show.</summary>
public static class SampleData
{
    public static bool Load(HabitRepository repo, DateOnly today)
    {
        if (repo.GetHabits(includeInactive: true).Count > 0)
            return false; // never mix demo data into real data

        long health = repo.AddCategory("Health") ?? 0;
        long study = repo.AddCategory("Study") ?? 0;
        long home = repo.AddCategory("Home") ?? 0;

        const int daysBack = 45;
        DateOnly created = today.AddDays(-daysBack);

        var daily = new[]
        {
            repo.AddHabit("Drink water",      "8 glasses",           "daily",  health, created),
            repo.AddHabit("Exercise 30 min",  "Any workout",         "daily",  health, created),
            repo.AddHabit("Study SQL 1 hr",   "CSE 310 module work", "daily",  study,  created),
            repo.AddHabit("Read 20 pages",    null,                  "daily",  study,  created),
        };
        var weekly = new[]
        {
            repo.AddHabit("Clean the kitchen", "Deep clean",         "weekly", home,   created),
            repo.AddHabit("Weekly planning",   "Plan next week",     "weekly", study,  created),
        };

        // Deterministic pattern: each habit misses a different set of days, but "Drink water"
        // is done every day for the last 12 days so the demo shows a real streak.
        for (int back = 0; back <= daysBack; back++)
        {
            DateOnly date = today.AddDays(-back);
            for (int i = 0; i < daily.Length; i++)
            {
                bool done = i == 0 ? (back < 12 || back % 5 != 0) : (back + i * 2) % (3 + i) != 0;
                if (done)
                    repo.AddCompletion(daily[i], date, back == 0 ? "Done today" : null);
            }
        }

        for (int week = 0; week <= daysBack / 7; week++)
        {
            DateOnly monday = DateText.WeekStart(today).AddDays(-7 * week);
            for (int i = 0; i < weekly.Length; i++)
            {
                DateOnly date = monday.AddDays(2 + i * 3); // Wed / Sat
                if (date > today || date < created) continue;
                if (week == 3 && i == 0) continue; // one missed week
                repo.AddCompletion(weekly[i], date, null);
            }
        }

        return true;
    }
}
