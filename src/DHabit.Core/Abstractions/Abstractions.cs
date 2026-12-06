using DHabit.Core.Domain;

namespace DHabit.Core.Abstractions;

public interface IHabitRepository
{
    Task<IReadOnlyList<Habit>> GetAllAsync();
    Task<Habit?> GetAsync(Guid id);
    Task SaveAsync(Habit habit);
    Task DeleteAsync(Guid id);
    Task ReplaceAllAsync(IEnumerable<Habit> habits, IEnumerable<CheckIn> checkIns);
}

public interface ICheckInRepository
{
    Task<IReadOnlyList<CheckIn>> GetForHabitAsync(Guid habitId);
    Task<IReadOnlyList<CheckIn>> GetAllAsync();
    Task<IReadOnlyList<CheckIn>> GetRangeAsync(DateOnly from, DateOnly to);
    Task SetAsync(Guid habitId, DateOnly date, CheckInStatus? status);
}

public interface ISettingsRepository
{
    Task<AppSettings> GetAsync();
    Task SaveAsync(AppSettings settings);
}

public interface IReminderScheduler
{
    Task RescheduleAllAsync();
}

public interface IWidgetUpdater
{
    void Refresh();
}
