namespace DHabit.Core.Domain;

public enum ScheduleType { Daily = 0, Weekdays = 1 }
public enum CheckInStatus { Done = 0, Rest = 1 }

[Flags]
public enum WeekdayMask : byte
{
    None = 0, Monday = 1, Tuesday = 2, Wednesday = 4, Thursday = 8,
    Friday = 16, Saturday = 32, Sunday = 64,
    All = Monday | Tuesday | Wednesday | Thursday | Friday | Saturday | Sunday
}

public static class WeekdayMaskExtensions
{
    public static WeekdayMask FromDayOfWeek(DayOfWeek d) => d switch
    {
        DayOfWeek.Monday => WeekdayMask.Monday,
        DayOfWeek.Tuesday => WeekdayMask.Tuesday,
        DayOfWeek.Wednesday => WeekdayMask.Wednesday,
        DayOfWeek.Thursday => WeekdayMask.Thursday,
        DayOfWeek.Friday => WeekdayMask.Friday,
        DayOfWeek.Saturday => WeekdayMask.Saturday,
        _ => WeekdayMask.Sunday
    };
}

public sealed record ArchivePeriod(Guid Id, DateOnly From, DateOnly? To);

public sealed record HabitSchedule(
    ScheduleType Type, WeekdayMask Days, DateOnly StartDate,
    IReadOnlyList<(DateOnly From, DateOnly? To)>? ArchivePeriods = null)
{
    public bool IsScheduled(DateOnly date)
    {
        if (date < StartDate) return false;
        if (ArchivePeriods is not null)
            foreach (var (from, to) in ArchivePeriods)
                if (date >= from && (to is null || date < to)) return false;
        if (Type == ScheduleType.Daily) return true;
        return (Days & WeekdayMaskExtensions.FromDayOfWeek(date.DayOfWeek)) != 0;
    }
}

public sealed class Habit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string ColorKey { get; set; } = "moss";
    public string? IconKey { get; set; }
    public ScheduleType ScheduleType { get; set; } = ScheduleType.Daily;
    public WeekdayMask WeekdaysMask { get; set; } = WeekdayMask.All;
    public DateOnly StartDate { get; set; }
    public int SortOrder { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<Reminder> Reminders { get; set; } = new();
    public List<ArchivePeriod> ArchivePeriods { get; set; } = new();

    public HabitSchedule ToSchedule() => new(
        ScheduleType, ScheduleType == ScheduleType.Daily ? WeekdayMask.All : WeekdaysMask, StartDate,
        ArchivePeriods.Select(p => (p.From, p.To)).ToList());
}

public sealed record CheckIn(Guid Id, Guid HabitId, DateOnly Date, CheckInStatus Status, DateTimeOffset CreatedAt);

public sealed record Reminder(Guid Id, TimeOnly Time, bool IsEnabled);

public enum ThemeSetting { System = 0, Light = 1, Dark = 2 }

public sealed class AppSettings
{
    public ThemeSetting Theme { get; set; } = ThemeSetting.System;
    public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;
    public TimeOnly DayStartsAt { get; set; } = new(0, 0);
    public string Language { get; set; } = "es";
    public DateTimeOffset? LastBackupAt { get; set; }
    public bool OnboardingDone { get; set; }
}

public enum DayState
{
    NotScheduled, Future, TodayPending, TodayDone, Done, Rest, Missed, Extra
}

public static class DayStateResolver
{
    public static DayState Resolve(HabitSchedule schedule, CheckInStatus? status, DateOnly day, DateOnly today)
    {
        bool scheduled = schedule.IsScheduled(day);
        if (status == CheckInStatus.Rest) return DayState.Rest;
        if (status == CheckInStatus.Done)
        {
            if (!scheduled) return DayState.Extra;
            return day == today ? DayState.TodayDone : DayState.Done;
        }
        if (!scheduled) return DayState.NotScheduled;
        if (day > today) return DayState.Future;
        return day == today ? DayState.TodayPending : DayState.Missed;
    }
}

public readonly record struct StreakResult(int Current, int Best);

public static class StreakCalculator
{
    public static StreakResult Calculate(
        HabitSchedule schedule,
        IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns,
        DateOnly today)
    {
        int current = 0, best = 0, run = 0;
        bool currentClosed = false;

        for (var day = today; day >= schedule.StartDate; day = day.AddDays(-1))
        {
            bool hasCheckIn = checkIns.TryGetValue(day, out var status);

            if (!schedule.IsScheduled(day)) continue;
            if (hasCheckIn && status == CheckInStatus.Rest) continue;

            if (hasCheckIn && status == CheckInStatus.Done)
            {
                run++;
            }
            else if (day == today)
            {
                continue;
            }
            else
            {
                if (!currentClosed) { current = run; currentClosed = true; }
                best = Math.Max(best, run);
                run = 0;
            }
        }

        if (!currentClosed) current = run;
        best = Math.Max(best, run);
        return new StreakResult(current, best);
    }
}

public static class RestPolicy
{
    public const int MaxRestsPerWindow = 2;
    public const int WindowDays = 7;

    /// <summary>RN-09: máximo 2 descansos en cualquier ventana de 7 días que incluya <paramref name="day"/>.</summary>
    public static bool CanRest(IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns, DateOnly day)
    {
        if (checkIns.TryGetValue(day, out var s) && s == CheckInStatus.Rest) return true;
        for (int offset = -(WindowDays - 1); offset <= 0; offset++)
        {
            int count = 1;
            var start = day.AddDays(offset);
            for (int i = 0; i < WindowDays; i++)
            {
                var d = start.AddDays(i);
                if (d != day && checkIns.TryGetValue(d, out var st) && st == CheckInStatus.Rest) count++;
            }
            if (count > MaxRestsPerWindow) return false;
        }
        return true;
    }
}
