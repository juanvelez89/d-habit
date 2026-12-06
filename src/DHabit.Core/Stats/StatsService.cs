using DHabit.Core.Domain;

namespace DHabit.Core.Stats;

public readonly record struct Completion(int Done, int Total)
{
    /// <summary>0..100 o null si no hay días que contar.</summary>
    public double? Percent => Total == 0 ? null : Math.Round(100.0 * Done / Total, 1);
}

public static class StatsService
{
    /// <summary>RN-05. Ventana [from, to] inclusiva; hoy pendiente no cuenta.</summary>
    public static Completion Completion(
        HabitSchedule schedule, IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns,
        DateOnly from, DateOnly to, DateOnly today)
    {
        int done = 0, total = 0;
        if (from < schedule.StartDate) from = schedule.StartDate;
        for (var d = from; d <= to && d <= today; d = d.AddDays(1))
        {
            if (!schedule.IsScheduled(d)) continue;
            bool has = checkIns.TryGetValue(d, out var st);
            if (has && st == CheckInStatus.Rest) continue;
            if (has && st == CheckInStatus.Done) { done++; total++; }
            else if (d != today) total++;
        }
        return new Completion(done, total);
    }

    public static Completion LastDays(
        HabitSchedule schedule, IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns, DateOnly today, int days) =>
        Completion(schedule, checkIns, today.AddDays(-(days - 1)), today, today);

    public static Completion AllTime(
        HabitSchedule schedule, IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns, DateOnly today) =>
        Completion(schedule, checkIns, schedule.StartDate, today, today);

    /// <summary>RN-10: todos los Done, programados o extra.</summary>
    public static int TotalDone(IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns) =>
        checkIns.Count(kv => kv.Value == CheckInStatus.Done);

    /// <summary>Cumplimiento por día de la semana (clave = DayOfWeek).</summary>
    public static Dictionary<DayOfWeek, Completion> ByWeekday(
        HabitSchedule schedule, IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns, DateOnly today)
    {
        var done = new int[7]; var total = new int[7];
        for (var d = schedule.StartDate; d <= today; d = d.AddDays(1))
        {
            if (!schedule.IsScheduled(d)) continue;
            bool has = checkIns.TryGetValue(d, out var st);
            if (has && st == CheckInStatus.Rest) continue;
            int i = (int)d.DayOfWeek;
            if (has && st == CheckInStatus.Done) { done[i]++; total[i]++; }
            else if (d != today) total[i]++;
        }
        return Enumerable.Range(0, 7).ToDictionary(i => (DayOfWeek)i, i => new Completion(done[i], total[i]));
    }

    /// <summary>Cumplimiento por semana de las últimas <paramref name="weeks"/> semanas (más antigua primero).</summary>
    public static List<Completion> Weekly(
        HabitSchedule schedule, IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns,
        DateOnly today, DayOfWeek firstDay, int weeks = 12)
    {
        var start = StartOfWeek(today, firstDay).AddDays(-7 * (weeks - 1));
        var list = new List<Completion>();
        for (int w = 0; w < weeks; w++)
        {
            var from = start.AddDays(7 * w);
            list.Add(Completion(schedule, checkIns, from, from.AddDays(6), today));
        }
        return list;
    }

    public static DateOnly StartOfWeek(DateOnly date, DayOfWeek firstDay)
    {
        int diff = ((int)date.DayOfWeek - (int)firstDay + 7) % 7;
        return date.AddDays(-diff);
    }
}
