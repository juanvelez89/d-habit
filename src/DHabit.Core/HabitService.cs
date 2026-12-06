using DHabit.Core.Abstractions;
using DHabit.Core.Backup;
using DHabit.Core.Domain;
using DHabit.Core.Stats;
using DHabit.Core.Time;

namespace DHabit.Core;

public sealed class HabitSnapshot(Habit habit, IReadOnlyDictionary<DateOnly, CheckInStatus> checkIns, DateOnly today)
{
    public Habit Habit { get; } = habit;
    public IReadOnlyDictionary<DateOnly, CheckInStatus> CheckIns { get; } = checkIns;
    public DateOnly Today { get; } = today;
    public HabitSchedule Schedule { get; } = habit.ToSchedule();
    public StreakResult Streak => StreakCalculator.Calculate(Schedule, CheckIns, Today);
    public bool ScheduledToday => Schedule.IsScheduled(Today);
    public CheckInStatus? StatusOn(DateOnly d) => CheckIns.TryGetValue(d, out var s) ? s : null;
    public DayState StateOn(DateOnly d) => DayStateResolver.Resolve(Schedule, StatusOn(d), d, Today);
    public bool DoneToday => StatusOn(Today) == CheckInStatus.Done;
}

public sealed class HabitLimitException() : Exception("Máximo 50 hábitos activos.");
public sealed class RestLimitException() : Exception("Máximo 2 descansos por semana.");
public sealed class InvalidDayException(string msg) : Exception(msg);

public sealed class HabitService(
    IHabitRepository habits, ICheckInRepository checkIns, ISettingsRepository settings, IClock clock,
    IReminderScheduler? scheduler = null, IWidgetUpdater? widget = null)
{
    public const int MaxActiveHabits = 50;
    public const int MaxNameLength = 60;
    public const int MaxDescriptionLength = 200;

    public event Action? Changed;

    /// <summary>Avisa a la UI de cambios hechos fuera de la app (p. ej. desde el widget).</summary>
    public void NotifyExternalChange() => Changed?.Invoke();

    public Task<AppSettings> GetSettingsAsync() => settings.GetAsync();

    public async Task<DateOnly> TodayAsync()
    {
        var s = await settings.GetAsync();
        return LogicalDay.Today(clock.Now, s.DayStartsAt);
    }

    public async Task<List<HabitSnapshot>> GetSnapshotsAsync(bool archived = false)
    {
        var today = await TodayAsync();
        var all = await habits.GetAllAsync();
        var cis = (await checkIns.GetAllAsync()).ToLookup(c => c.HabitId);
        return all.Where(h => h.IsArchived == archived)
            .Select(h => new HabitSnapshot(h, cis[h.Id].ToDictionary(c => c.Date, c => c.Status), today))
            .ToList();
    }

    public async Task<HabitSnapshot?> GetSnapshotAsync(Guid id)
    {
        var h = await habits.GetAsync(id);
        if (h is null) return null;
        var today = await TodayAsync();
        var cis = (await checkIns.GetForHabitAsync(id)).ToDictionary(c => c.Date, c => c.Status);
        return new HabitSnapshot(h, cis, today);
    }

    public static string? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "required";
        if (name.Trim().Length > MaxNameLength) return "too-long";
        return null;
    }

    public async Task SaveHabitAsync(Habit h)
    {
        if (ValidateName(h.Name) is not null) throw new ArgumentException("Nombre no válido.");
        if ((h.Description?.Length ?? 0) > MaxDescriptionLength) throw new ArgumentException("Descripción demasiado larga.");
        if (h.ScheduleType == ScheduleType.Weekdays && h.WeekdaysMask == WeekdayMask.None)
            throw new ArgumentException("Elige al menos un día.");

        var existing = await habits.GetAsync(h.Id);
        var now = DateTimeOffset.Now;
        if (existing is null)
        {
            var all = await habits.GetAllAsync();
            if (all.Count(x => !x.IsArchived) >= MaxActiveHabits) throw new HabitLimitException();
            h.CreatedAt = now;
            h.SortOrder = all.Count == 0 ? 0 : all.Max(x => x.SortOrder) + 1;
            h.ArchivePeriods = new();
        }
        else
        {
            h.CreatedAt = existing.CreatedAt;
            h.SortOrder = existing.SortOrder;
            h.IsArchived = existing.IsArchived;
            h.ArchivePeriods = existing.ArchivePeriods;
        }
        h.Name = h.Name.Trim();
        h.Description = string.IsNullOrWhiteSpace(h.Description) ? null : h.Description.Trim();
        h.UpdatedAt = now;
        await habits.SaveAsync(h);
        await AfterWriteAsync();
    }

    public async Task ToggleDoneAsync(Guid habitId, DateOnly date)
    {
        var snap = await RequireEditableAsync(habitId, date);
        var current = snap.StatusOn(date);
        await checkIns.SetAsync(habitId, date, current == CheckInStatus.Done ? null : CheckInStatus.Done);
        await AfterWriteAsync();
    }

    public async Task ToggleRestAsync(Guid habitId, DateOnly date)
    {
        var snap = await RequireEditableAsync(habitId, date);
        if (!snap.Schedule.IsScheduled(date)) throw new InvalidDayException("No se puede descansar en un día no programado.");
        if (snap.StatusOn(date) == CheckInStatus.Rest)
        {
            await checkIns.SetAsync(habitId, date, null);
        }
        else
        {
            if (!RestPolicy.CanRest(snap.CheckIns, date)) throw new RestLimitException();
            await checkIns.SetAsync(habitId, date, CheckInStatus.Rest);
        }
        await AfterWriteAsync();
    }

    public async Task<bool> CanRestAsync(Guid habitId, DateOnly date)
    {
        var snap = await GetSnapshotAsync(habitId);
        return snap is not null && snap.Schedule.IsScheduled(date) && RestPolicy.CanRest(snap.CheckIns, date);
    }

    async Task<HabitSnapshot> RequireEditableAsync(Guid habitId, DateOnly date)
    {
        var snap = await GetSnapshotAsync(habitId) ?? throw new InvalidDayException("Hábito no encontrado.");
        if (date > snap.Today) throw new InvalidDayException("Los días futuros no se pueden marcar.");
        if (date < snap.Habit.StartDate) throw new InvalidDayException("Día anterior a la fecha de inicio.");
        return snap;
    }

    public async Task ArchiveAsync(Guid id)
    {
        var h = await habits.GetAsync(id);
        if (h is null || h.IsArchived) return;
        var today = await TodayAsync();
        h.IsArchived = true;
        h.ArchivePeriods.Add(new ArchivePeriod(Guid.NewGuid(), today, null));
        h.UpdatedAt = DateTimeOffset.Now;
        await habits.SaveAsync(h);
        await AfterWriteAsync();
    }

    public async Task RestoreAsync(Guid id)
    {
        var h = await habits.GetAsync(id);
        if (h is null || !h.IsArchived) return;
        var all = await habits.GetAllAsync();
        if (all.Count(x => !x.IsArchived) >= MaxActiveHabits) throw new HabitLimitException();
        var today = await TodayAsync();
        h.IsArchived = false;
        h.ArchivePeriods = h.ArchivePeriods
            .Select(p => p.To is null ? p with { To = today } : p)
            .Where(p => p.To is null || p.To > p.From)
            .ToList();
        h.UpdatedAt = DateTimeOffset.Now;
        await habits.SaveAsync(h);
        await AfterWriteAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await habits.DeleteAsync(id);
        await AfterWriteAsync();
    }

    public async Task MoveAsync(Guid id, int delta)
    {
        var active = (await habits.GetAllAsync()).Where(h => !h.IsArchived).OrderBy(h => h.SortOrder).ToList();
        int i = active.FindIndex(h => h.Id == id);
        int j = i + delta;
        if (i < 0 || j < 0 || j >= active.Count) return;
        (active[i].SortOrder, active[j].SortOrder) = (active[j].SortOrder, active[i].SortOrder);
        if (active[i].SortOrder == active[j].SortOrder) { active[i].SortOrder = j; active[j].SortOrder = i; }
        await habits.SaveAsync(active[i]);
        await habits.SaveAsync(active[j]);
        await AfterWriteAsync();
    }

    public async Task<string> ExportAsync(string appVersion, string platform)
    {
        var s = await settings.GetAsync();
        var json = BackupSerializer.Serialize(s, await habits.GetAllAsync(), await checkIns.GetAllAsync(),
            DateTimeOffset.Now, appVersion, platform);
        s.LastBackupAt = DateTimeOffset.Now;
        await settings.SaveAsync(s);
        return json;
    }

    public async Task ImportAsync(ImportedData data)
    {
        var current = await settings.GetAsync();
        data.Settings.LastBackupAt = current.LastBackupAt;
        await habits.ReplaceAllAsync(data.Habits, data.CheckIns);
        await settings.SaveAsync(data.Settings);
        await AfterWriteAsync();
    }

    public async Task DeleteAllAsync()
    {
        await habits.ReplaceAllAsync(Array.Empty<Habit>(), Array.Empty<CheckIn>());
        await AfterWriteAsync();
    }

    public async Task SaveSettingsAsync(AppSettings s)
    {
        await settings.SaveAsync(s);
        await AfterWriteAsync();
    }

    async Task AfterWriteAsync()
    {
        if (scheduler is not null) { try { await scheduler.RescheduleAllAsync(); } catch { } }
        widget?.Refresh();
        Changed?.Invoke();
    }
}

