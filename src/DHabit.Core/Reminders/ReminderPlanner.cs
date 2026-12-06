using DHabit.Core.Domain;

namespace DHabit.Core.Reminders;

public sealed record PlannedReminder(Guid HabitId, string HabitName, DateTime At);

public static class ReminderPlanner
{
    public const int Budget = 60;
    public const int MaxWindowDays = 7;

    /// <summary>ventana_días = clamp(floor(60 ÷ recordatorios activos por día), 1, 7)</summary>
    public static int WindowDays(int activeRemindersPerDay) =>
        activeRemindersPerDay <= 0 ? MaxWindowDays : Math.Clamp(Budget / activeRemindersPerDay, 1, MaxWindowDays);

    public static List<PlannedReminder> Plan(
        IEnumerable<Habit> habits, Func<Guid, bool> doneToday, DateTime now, DateOnly today)
    {
        var active = habits.Where(h => !h.IsArchived).ToList();
        int perDay = active.Sum(h => h.Reminders.Count(r => r.IsEnabled));
        int window = WindowDays(perDay);
        var result = new List<PlannedReminder>();

        foreach (var h in active)
        {
            var schedule = h.ToSchedule();
            foreach (var r in h.Reminders.Where(r => r.IsEnabled))
                for (int i = 0; i < window; i++)
                {
                    var day = today.AddDays(i);
                    if (!schedule.IsScheduled(day)) continue;
                    if (i == 0 && doneToday(h.Id)) continue;
                    var at = day.ToDateTime(r.Time);
                    if (at <= now) continue;
                    result.Add(new PlannedReminder(h.Id, h.Name, at));
                }
        }

        return result.OrderBy(p => p.At).Take(Budget).ToList();
    }
}
