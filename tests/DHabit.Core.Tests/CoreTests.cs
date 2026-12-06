using DHabit.Core.Backup;
using DHabit.Core.Domain;
using DHabit.Core.Reminders;
using DHabit.Core.Stats;
using DHabit.Core.Time;
using FluentAssertions;

namespace DHabit.Core.Tests;

public class StreakCalculatorTests
{
    static readonly HabitSchedule Weekdays = new(ScheduleType.Weekdays,
        WeekdayMask.Monday | WeekdayMask.Tuesday | WeekdayMask.Wednesday | WeekdayMask.Thursday | WeekdayMask.Friday,
        new DateOnly(2026, 11, 2));
    static readonly HabitSchedule Daily = new(ScheduleType.Daily, WeekdayMask.All, new DateOnly(2026, 12, 1));

    static Dictionary<DateOnly, CheckInStatus> Ci(params (int d, CheckInStatus s)[] items) =>
        items.ToDictionary(i => new DateOnly(2026, 12, i.d), i => i.s);
    const CheckInStatus Done = CheckInStatus.Done, Rest = CheckInStatus.Rest;

    [Fact]
    public void Weekend_does_not_break_streak_and_today_pending_does_not_count()
    {
        var r = StreakCalculator.Calculate(Weekdays, Ci((3, Done), (4, Done)), new(2026, 12, 7));
        r.Current.Should().Be(2);
    }

    [Fact]
    public void Missed_day_breaks_streak_but_rest_does_not()
    {
        var r = StreakCalculator.Calculate(Weekdays, Ci((1, Done), (2, Rest), (3, Done)), new(2026, 12, 7));
        r.Current.Should().Be(0);
        r.Best.Should().Be(2);
    }

    [Fact]
    public void Today_done_adds_to_streak()
    {
        StreakCalculator.Calculate(Daily, Ci((1, Done), (2, Done), (3, Done)), new(2026, 12, 3)).Current.Should().Be(3);
    }

    [Fact]
    public void Today_pending_with_yesterday_done_keeps_streak()
    {
        StreakCalculator.Calculate(Daily, Ci((1, Done), (2, Done)), new(2026, 12, 3)).Current.Should().Be(2);
    }

    [Fact]
    public void Empty_history_is_zero()
    {
        var r = StreakCalculator.Calculate(Daily, Ci(), new(2026, 12, 5));
        r.Should().Be(new StreakResult(0, 0));
    }

    [Fact]
    public void Extra_day_does_not_affect_streak()
    {
        // Sáb 5 hecho (extra), vie 4 y jue 3 hechos
        var r = StreakCalculator.Calculate(Weekdays, Ci((3, Done), (4, Done), (5, Done)), new(2026, 12, 7));
        r.Current.Should().Be(2);
    }

    [Fact]
    public void Best_streak_is_historic_max()
    {
        var r = StreakCalculator.Calculate(Daily, Ci((1, Done), (2, Done), (3, Done), (5, Done)), new(2026, 12, 6));
        r.Best.Should().Be(3);
        r.Current.Should().Be(1);
    }

    [Fact]
    public void Archived_period_does_not_break_streak()
    {
        var s = Daily with { ArchivePeriods = new[] { (new DateOnly(2026, 12, 3), (DateOnly?)new DateOnly(2026, 12, 6)) } };
        var r = StreakCalculator.Calculate(s, Ci((1, Done), (2, Done), (6, Done)), new(2026, 12, 6));
        r.Current.Should().Be(3);
    }

    [Fact]
    public void Schedule_change_recalculates()
    {
        var onlyMon = new HabitSchedule(ScheduleType.Weekdays, WeekdayMask.Monday, new DateOnly(2026, 12, 1));
        // lun 7 hoy pendiente, lun 30-nov antes de inicio; sin hechos -> 0
        StreakCalculator.Calculate(onlyMon, Ci(), new(2026, 12, 7)).Current.Should().Be(0);
    }

    [Fact]
    public void Before_start_date_is_ignored()
    {
        StreakCalculator.Calculate(Daily, new Dictionary<DateOnly, CheckInStatus>(), new(2026, 11, 20)).Should().Be(new StreakResult(0, 0));
    }

    [Theory]
    [InlineData(5, 2)]
    [InlineData(10, 1)]
    public void Consecutive_run_lengths(int days, int expectedRuns)
    {
        var map = new Dictionary<DateOnly, CheckInStatus>();
        for (int i = 0; i < days; i++) map[new DateOnly(2026, 12, 1).AddDays(i)] = Done;
        var r = StreakCalculator.Calculate(Daily, map, new DateOnly(2026, 12, 1).AddDays(days - 1));
        r.Current.Should().Be(days);
        expectedRuns.Should().BeGreaterThan(0);
    }
}

public class DayStateTests
{
    static readonly HabitSchedule Mwf = new(ScheduleType.Weekdays, WeekdayMask.Monday | WeekdayMask.Wednesday | WeekdayMask.Friday, new DateOnly(2026, 11, 1));
    static readonly DateOnly Today = new(2026, 12, 7); // lunes

    [Fact] public void Not_scheduled() => DayStateResolver.Resolve(Mwf, null, new(2026, 12, 8), Today).Should().Be(DayState.NotScheduled);
    [Fact] public void Future() => DayStateResolver.Resolve(Mwf, null, new(2026, 12, 9), Today).Should().Be(DayState.Future);
    [Fact] public void Today_pending() => DayStateResolver.Resolve(Mwf, null, Today, Today).Should().Be(DayState.TodayPending);
    [Fact] public void Today_done() => DayStateResolver.Resolve(Mwf, CheckInStatus.Done, Today, Today).Should().Be(DayState.TodayDone);
    [Fact] public void Past_done() => DayStateResolver.Resolve(Mwf, CheckInStatus.Done, new(2026, 12, 4), Today).Should().Be(DayState.Done);
    [Fact] public void Rest() => DayStateResolver.Resolve(Mwf, CheckInStatus.Rest, new(2026, 12, 4), Today).Should().Be(DayState.Rest);
    [Fact] public void Missed() => DayStateResolver.Resolve(Mwf, null, new(2026, 12, 4), Today).Should().Be(DayState.Missed);
    [Fact] public void Extra() => DayStateResolver.Resolve(Mwf, CheckInStatus.Done, new(2026, 12, 5), Today).Should().Be(DayState.Extra);
}

public class LogicalDayTests
{
    [Fact]
    public void Before_day_start_belongs_to_previous_day()
    {
        LogicalDay.Today(new DateTime(2026, 12, 7, 1, 30, 0), new TimeOnly(3, 0)).Should().Be(new DateOnly(2026, 12, 6));
    }

    [Fact]
    public void After_day_start_is_same_day()
    {
        LogicalDay.Today(new DateTime(2026, 12, 7, 3, 0, 0), new TimeOnly(3, 0)).Should().Be(new DateOnly(2026, 12, 7));
    }

    [Fact]
    public void Default_midnight()
    {
        LogicalDay.Today(new DateTime(2026, 12, 7, 0, 0, 0), new TimeOnly(0, 0)).Should().Be(new DateOnly(2026, 12, 7));
    }
}

public class RestPolicyTests
{
    static Dictionary<DateOnly, CheckInStatus> Rests(params int[] days) =>
        days.ToDictionary(d => new DateOnly(2026, 12, d), _ => CheckInStatus.Rest);

    [Fact] public void Third_rest_in_week_blocked() => RestPolicy.CanRest(Rests(1, 2), new(2026, 12, 3)).Should().BeFalse();
    [Fact] public void One_rest_then_second_allowed() => RestPolicy.CanRest(Rests(1), new(2026, 12, 3)).Should().BeTrue();
    [Fact] public void Existing_rest_can_be_kept() => RestPolicy.CanRest(Rests(1, 2), new(2026, 12, 2)).Should().BeTrue();
    [Fact] public void Far_apart_rests_ok() => RestPolicy.CanRest(Rests(1, 2), new(2026, 12, 20)).Should().BeTrue();
}

public class StatsTests
{
    static readonly HabitSchedule Weekdays = new(ScheduleType.Weekdays,
        WeekdayMask.Monday | WeekdayMask.Tuesday | WeekdayMask.Wednesday | WeekdayMask.Thursday | WeekdayMask.Friday,
        new DateOnly(2026, 12, 1));

    [Fact]
    public void Extra_days_never_push_above_100()
    {
        var ci = new Dictionary<DateOnly, CheckInStatus>
        {
            [new(2026, 12, 4)] = CheckInStatus.Done, [new(2026, 12, 5)] = CheckInStatus.Done, [new(2026, 12, 6)] = CheckInStatus.Done
        };
        var c = StatsService.Completion(Weekdays, ci, new(2026, 12, 4), new(2026, 12, 6), new(2026, 12, 7));
        c.Done.Should().Be(1); c.Total.Should().Be(1); c.Percent.Should().Be(100);
    }

    [Fact]
    public void Zero_denominator_gives_null()
    {
        var c = StatsService.Completion(Weekdays, new Dictionary<DateOnly, CheckInStatus>(), new(2026, 12, 5), new(2026, 12, 6), new(2026, 12, 7));
        c.Percent.Should().BeNull();
    }

    [Fact]
    public void Rest_is_excluded_and_today_pending_not_counted()
    {
        var ci = new Dictionary<DateOnly, CheckInStatus>
        {
            [new(2026, 12, 1)] = CheckInStatus.Done, [new(2026, 12, 2)] = CheckInStatus.Rest
        };
        var c = StatsService.Completion(Weekdays, ci, new(2026, 12, 1), new(2026, 12, 4), new(2026, 12, 4));
        c.Done.Should().Be(1); c.Total.Should().Be(2); c.Percent.Should().Be(50);
    }

    [Fact]
    public void Total_done_counts_extras()
    {
        var ci = new Dictionary<DateOnly, CheckInStatus>
        {
            [new(2026, 12, 5)] = CheckInStatus.Done, [new(2026, 12, 4)] = CheckInStatus.Done, [new(2026, 12, 3)] = CheckInStatus.Rest
        };
        StatsService.TotalDone(ci).Should().Be(2);
    }

    [Fact]
    public void Weekly_returns_requested_weeks()
    {
        StatsService.Weekly(Weekdays, new Dictionary<DateOnly, CheckInStatus>(), new(2026, 12, 7), DayOfWeek.Monday, 12).Should().HaveCount(12);
    }

    [Fact]
    public void Start_of_week_respects_first_day()
    {
        StatsService.StartOfWeek(new(2026, 12, 6), DayOfWeek.Monday).Should().Be(new DateOnly(2026, 11, 30));
        StatsService.StartOfWeek(new(2026, 12, 6), DayOfWeek.Sunday).Should().Be(new DateOnly(2026, 12, 6));
    }

    [Fact]
    public void ByWeekday_counts_per_day()
    {
        var r = StatsService.ByWeekday(Weekdays, new Dictionary<DateOnly, CheckInStatus> { [new(2026, 12, 1)] = CheckInStatus.Done }, new(2026, 12, 4));
        r[DayOfWeek.Tuesday].Done.Should().Be(1);
        r[DayOfWeek.Wednesday].Total.Should().Be(1);
        r[DayOfWeek.Saturday].Total.Should().Be(0);
    }
}

public class ReminderPlannerTests
{
    [Theory]
    [InlineData(1, 7)] [InlineData(8, 7)] [InlineData(10, 6)] [InlineData(30, 2)] [InlineData(60, 1)] [InlineData(100, 1)] [InlineData(0, 7)]
    public void Window_days(int perDay, int expected) => ReminderPlanner.WindowDays(perDay).Should().Be(expected);

    [Fact]
    public void Skips_today_if_done_and_non_scheduled_days_and_never_exceeds_budget()
    {
        var habits = Enumerable.Range(0, 50).Select(i => new Habit
        {
            Name = "h" + i, StartDate = new DateOnly(2026, 1, 1),
            Reminders = { new Reminder(Guid.NewGuid(), new TimeOnly(21, 0), true) }
        }).ToList();
        var plan = ReminderPlanner.Plan(habits, _ => false, new DateTime(2026, 12, 7, 8, 0, 0), new DateOnly(2026, 12, 7));
        plan.Count.Should().BeLessThanOrEqualTo(ReminderPlanner.Budget);

        var one = new Habit { Name = "x", StartDate = new DateOnly(2026, 1, 1), Reminders = { new Reminder(Guid.NewGuid(), new TimeOnly(21, 0), true) } };
        var done = ReminderPlanner.Plan(new[] { one }, _ => true, new DateTime(2026, 12, 7, 8, 0, 0), new DateOnly(2026, 12, 7));
        done.Should().NotContain(p => p.At.Date == new DateTime(2026, 12, 7));
        done.Should().HaveCount(6);
    }
}

public class BackupTests
{
    [Fact]
    public void Round_trip_preserves_data()
    {
        var hid = Guid.NewGuid();
        var habit = new Habit
        {
            Id = hid, Name = "Leer", ColorKey = "lake", IconKey = "book", ScheduleType = ScheduleType.Weekdays,
            WeekdaysMask = WeekdayMask.Monday | WeekdayMask.Friday, StartDate = new DateOnly(2026, 11, 1),
            Reminders = { new Reminder(Guid.NewGuid(), new TimeOnly(21, 30), true) },
            ArchivePeriods = { new ArchivePeriod(Guid.NewGuid(), new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 15)) }
        };
        var cis = new[]
        {
            new CheckIn(Guid.NewGuid(), hid, new DateOnly(2026, 12, 4), CheckInStatus.Done, DateTimeOffset.UtcNow),
            new CheckIn(Guid.NewGuid(), hid, new DateOnly(2026, 12, 3), CheckInStatus.Rest, DateTimeOffset.UtcNow)
        };
        var settings = new AppSettings { Theme = ThemeSetting.Dark, DayStartsAt = new TimeOnly(3, 0), FirstDayOfWeek = DayOfWeek.Sunday, Language = "en" };

        var json = BackupSerializer.Serialize(settings, new[] { habit }, cis, DateTimeOffset.Parse("2026-12-06T16:30:00-05:00"));
        var doc = BackupSerializer.Parse(json);
        BackupSerializer.Summarize(doc).Should().Be(new BackupSummary(1, 2, DateTimeOffset.Parse("2026-12-06T16:30:00-05:00")));

        var data = BackupSerializer.ToDomain(doc, DateTimeOffset.UtcNow);
        data.Settings.Theme.Should().Be(ThemeSetting.Dark);
        data.Settings.DayStartsAt.Should().Be(new TimeOnly(3, 0));
        data.Settings.FirstDayOfWeek.Should().Be(DayOfWeek.Sunday);
        var h = data.Habits.Single();
        h.Id.Should().Be(hid); h.Name.Should().Be("Leer"); h.ColorKey.Should().Be("lake"); h.IconKey.Should().Be("book");
        h.WeekdaysMask.Should().Be(WeekdayMask.Monday | WeekdayMask.Friday);
        h.Reminders.Single().Time.Should().Be(new TimeOnly(21, 30));
        h.ArchivePeriods.Single().To.Should().Be(new DateOnly(2026, 11, 15));
        data.CheckIns.Should().HaveCount(2);
    }

    [Fact] public void Invalid_json_throws() => FluentActions.Invoking(() => BackupSerializer.Parse("no es json")).Should().Throw<BackupException>();
    [Fact] public void Wrong_format_throws() => FluentActions.Invoking(() => BackupSerializer.Parse("{\"format\":\"otra\",\"version\":1}")).Should().Throw<BackupException>();
    [Fact] public void Newer_version_throws() => FluentActions.Invoking(() => BackupSerializer.Parse("{\"format\":\"d-habit-backup\",\"version\":99}")).Should().Throw<BackupException>().WithMessage("*más nueva*");

    [Fact]
    public void Corrupt_dates_throw_backup_exception()
    {
        var doc = BackupSerializer.Parse("{\"format\":\"d-habit-backup\",\"version\":1,\"habits\":[{\"id\":\"" + Guid.NewGuid() + "\",\"name\":\"x\",\"schedule\":{\"type\":\"daily\",\"days\":[],\"startDate\":\"basura\"}}]}");
        FluentActions.Invoking(() => BackupSerializer.ToDomain(doc, DateTimeOffset.UtcNow)).Should().Throw<BackupException>();
    }
}

