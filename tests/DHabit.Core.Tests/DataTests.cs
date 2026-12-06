using DHabit.Core;
using DHabit.Core.Backup;
using DHabit.Core.Domain;
using DHabit.Core.Time;
using DHabit.Data;
using FluentAssertions;

namespace DHabit.Core.Tests;

public sealed class FakeClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

public sealed class IntegrationFixture : IDisposable
{
    public string Dir { get; } = Path.Combine(Path.GetTempPath(), "dhabit-tests-" + Guid.NewGuid().ToString("N"));
    public DataServices Data { get; }
    public FakeClock Clock { get; } = new(new DateTime(2026, 12, 7, 10, 0, 0));
    public HabitService Service { get; }

    public IntegrationFixture()
    {
        Directory.CreateDirectory(Dir);
        Data = DHabitDataFactory.Create(Path.Combine(Dir, "t.db3"));
        Service = new HabitService(Data.Habits, Data.CheckIns, Data.Settings, Clock);
    }

    public Habit NewHabit(string name = "Leer", DateOnly? start = null) =>
        new() { Name = name, StartDate = start ?? new DateOnly(2026, 12, 1) };

    public void Dispose()
    {
        Data.Database.Dispose();
        SQLitePCL.raw.sqlite3_shutdown();
        try { Directory.Delete(Dir, true); } catch { }
    }
}

public class DataTests : IDisposable
{
    readonly IntegrationFixture f = new();
    public void Dispose() => f.Dispose();

    [Fact]
    public async Task Habit_round_trips_through_sqlite()
    {
        var h = f.NewHabit();
        h.ScheduleType = ScheduleType.Weekdays;
        h.WeekdaysMask = WeekdayMask.Monday | WeekdayMask.Friday;
        h.Description = "20 páginas";
        h.Reminders.Add(new Reminder(Guid.NewGuid(), new TimeOnly(21, 30), true));
        await f.Service.SaveHabitAsync(h);

        var loaded = await f.Data.Habits.GetAsync(h.Id);
        loaded.Should().NotBeNull();
        loaded!.Name.Should().Be("Leer");
        loaded.WeekdaysMask.Should().Be(WeekdayMask.Monday | WeekdayMask.Friday);
        loaded.Reminders.Single().Time.Should().Be(new TimeOnly(21, 30));
        loaded.StartDate.Should().Be(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public async Task Check_in_is_unique_per_day_and_toggles()
    {
        var h = f.NewHabit();
        await f.Service.SaveHabitAsync(h);
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 5));
        (await f.Data.CheckIns.GetForHabitAsync(h.Id)).Should().HaveCount(1);
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 5));
        (await f.Data.CheckIns.GetForHabitAsync(h.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Future_days_cannot_be_marked()
    {
        var h = f.NewHabit();
        await f.Service.SaveHabitAsync(h);
        await FluentActions.Invoking(() => f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 8)))
            .Should().ThrowAsync<InvalidDayException>();
    }

    [Fact]
    public async Task Deleting_habit_cascades()
    {
        var h = f.NewHabit();
        h.Reminders.Add(new Reminder(Guid.NewGuid(), new TimeOnly(8, 0), true));
        await f.Service.SaveHabitAsync(h);
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 5));
        await f.Service.DeleteAsync(h.Id);
        (await f.Data.CheckIns.GetAllAsync()).Should().BeEmpty();
        f.Data.Database.Run(c => c.ExecuteScalar<int>("SELECT COUNT(*) FROM Reminder")).Should().Be(0);
    }

    [Fact]
    public async Task Archive_and_restore_keeps_streak()
    {
        var h = f.NewHabit();
        await f.Service.SaveHabitAsync(h);
        f.Clock.Now = new DateTime(2026, 12, 3, 10, 0, 0);
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 1));
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 2));
        await f.Service.ArchiveAsync(h.Id);
        (await f.Service.GetSnapshotsAsync()).Should().BeEmpty();
        (await f.Service.GetSnapshotsAsync(archived: true)).Should().HaveCount(1);

        f.Clock.Now = new DateTime(2026, 12, 6, 10, 0, 0);
        await f.Service.RestoreAsync(h.Id);
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 6));
        var snap = (await f.Service.GetSnapshotAsync(h.Id))!;
        snap.Streak.Current.Should().Be(3);
    }

    [Fact]
    public async Task Rest_limit_is_enforced()
    {
        var h = f.NewHabit();
        await f.Service.SaveHabitAsync(h);
        await f.Service.ToggleRestAsync(h.Id, new DateOnly(2026, 12, 5));
        await f.Service.ToggleRestAsync(h.Id, new DateOnly(2026, 12, 6));
        await FluentActions.Invoking(() => f.Service.ToggleRestAsync(h.Id, new DateOnly(2026, 12, 7)))
            .Should().ThrowAsync<RestLimitException>();
    }

    [Fact]
    public async Task Limit_of_50_active_habits()
    {
        for (int i = 0; i < 50; i++) await f.Service.SaveHabitAsync(f.NewHabit("h" + i));
        await FluentActions.Invoking(() => f.Service.SaveHabitAsync(f.NewHabit("extra")))
            .Should().ThrowAsync<HabitLimitException>();
    }

    [Fact]
    public async Task Export_import_round_trip()
    {
        var h = f.NewHabit();
        await f.Service.SaveHabitAsync(h);
        await f.Service.ToggleDoneAsync(h.Id, new DateOnly(2026, 12, 5));
        var json = await f.Service.ExportAsync("1.0.0", "test");

        await f.Service.DeleteAllAsync();
        (await f.Data.Habits.GetAllAsync()).Should().BeEmpty();

        await f.Service.ImportAsync(BackupSerializer.ToDomain(BackupSerializer.Parse(json), DateTimeOffset.Now));
        (await f.Data.Habits.GetAllAsync()).Should().HaveCount(1);
        (await f.Data.CheckIns.GetAllAsync()).Should().HaveCount(1);
    }

    [Fact]
    public async Task Settings_persist_and_sync_widget_config()
    {
        await f.Service.SaveSettingsAsync(new AppSettings { Theme = ThemeSetting.Dark, DayStartsAt = new TimeOnly(3, 0), Language = "en" });
        var s = await f.Data.Settings.GetAsync();
        s.Theme.Should().Be(ThemeSetting.Dark);
        s.DayStartsAt.Should().Be(new TimeOnly(3, 0));
        f.Data.Database.Run(c => c.ExecuteScalar<string>("SELECT DayStartsAt FROM WidgetConfig WHERE Id = 1")).Should().Be("03:00");
    }

    [Fact]
    public void Foreign_keys_and_wal_are_on()
    {
        f.Data.Database.Run(c => c.ExecuteScalar<int>("PRAGMA foreign_keys")).Should().Be(1);
        f.Data.Database.Run(c => c.ExecuteScalar<string>("PRAGMA journal_mode")).Should().Be("wal");
    }

    [Fact]
    public async Task Logical_day_uses_day_starts_at()
    {
        await f.Service.SaveSettingsAsync(new AppSettings { DayStartsAt = new TimeOnly(3, 0) });
        f.Clock.Now = new DateTime(2026, 12, 7, 1, 0, 0);
        (await f.Service.TodayAsync()).Should().Be(new DateOnly(2026, 12, 6));
    }
}
