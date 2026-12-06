using System.Text.Json;
using DHabit.Core.Abstractions;
using DHabit.Core.Domain;

namespace DHabit.Data;

public sealed class HabitRepository(DHabitDatabase db) : IHabitRepository
{
    public Task<IReadOnlyList<Habit>> GetAllAsync() => Task.FromResult<IReadOnlyList<Habit>>(db.Run(c =>
    {
        var rows = c.Query<HabitRow>("SELECT * FROM Habit ORDER BY SortOrder, CreatedAt");
        var reminders = c.Query<ReminderRow>("SELECT * FROM Reminder").ToLookup(r => r.HabitId);
        var periods = c.Query<ArchivePeriodRow>("SELECT Id, HabitId, \"From\" AS \"From\", \"To\" AS \"To\" FROM ArchivePeriod").ToLookup(r => r.HabitId);
        return rows.Select(r => Map(r, reminders[r.Id], periods[r.Id])).ToList();
    }));

    public Task<Habit?> GetAsync(Guid id) => Task.FromResult(db.Run(c =>
    {
        var key = Fmt.G(id);
        var row = c.Query<HabitRow>("SELECT * FROM Habit WHERE Id = ?", key).FirstOrDefault();
        if (row is null) return null;
        var rem = c.Query<ReminderRow>("SELECT * FROM Reminder WHERE HabitId = ?", key);
        var per = c.Query<ArchivePeriodRow>("SELECT Id, HabitId, \"From\" AS \"From\", \"To\" AS \"To\" FROM ArchivePeriod WHERE HabitId = ?", key);
        return Map(row, rem, per);
    }));

    public Task SaveAsync(Habit h)
    {
        db.InTransaction(c => Write(c, h));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        db.Run(c => c.Execute("DELETE FROM Habit WHERE Id = ?", Fmt.G(id)));
        return Task.CompletedTask;
    }

    public Task ReplaceAllAsync(IEnumerable<Habit> habits, IEnumerable<CheckIn> checkIns)
    {
        db.InTransaction(c =>
        {
            c.Execute("DELETE FROM Habit");
            foreach (var h in habits) Write(c, h);
            foreach (var ci in checkIns) CheckInRepository.Upsert(c, ci.HabitId, ci.Date, ci.Status, ci.CreatedAt);
        });
        return Task.CompletedTask;
    }

    static void Write(SQLite.SQLiteConnection c, Habit h)
    {
        var id = Fmt.G(h.Id);
        c.Execute(@"INSERT INTO Habit(Id,Name,Description,ColorKey,IconKey,ScheduleType,WeekdaysMask,StartDate,SortOrder,IsArchived,CreatedAt,UpdatedAt)
                    VALUES(?,?,?,?,?,?,?,?,?,?,?,?)
                    ON CONFLICT(Id) DO UPDATE SET Name=excluded.Name, Description=excluded.Description, ColorKey=excluded.ColorKey,
                      IconKey=excluded.IconKey, ScheduleType=excluded.ScheduleType, WeekdaysMask=excluded.WeekdaysMask,
                      StartDate=excluded.StartDate, SortOrder=excluded.SortOrder, IsArchived=excluded.IsArchived, UpdatedAt=excluded.UpdatedAt",
            id, h.Name, h.Description, h.ColorKey, h.IconKey, (int)h.ScheduleType, (int)h.WeekdaysMask,
            Fmt.D(h.StartDate), h.SortOrder, h.IsArchived ? 1 : 0, Fmt.I(h.CreatedAt), Fmt.I(h.UpdatedAt));

        c.Execute("DELETE FROM Reminder WHERE HabitId = ?", id);
        foreach (var r in h.Reminders)
            c.Execute("INSERT INTO Reminder(Id,HabitId,Time,IsEnabled) VALUES(?,?,?,?)", Fmt.G(r.Id), id, Fmt.T(r.Time), r.IsEnabled ? 1 : 0);

        c.Execute("DELETE FROM ArchivePeriod WHERE HabitId = ?", id);
        foreach (var p in h.ArchivePeriods)
            c.Execute("INSERT INTO ArchivePeriod(Id,HabitId,\"From\",\"To\") VALUES(?,?,?,?)", Fmt.G(p.Id), id, Fmt.D(p.From), p.To is null ? null : Fmt.D(p.To.Value));
    }

    static Habit Map(HabitRow r, IEnumerable<ReminderRow> rem, IEnumerable<ArchivePeriodRow> per) => new()
    {
        Id = Guid.Parse(r.Id), Name = r.Name, Description = r.Description, ColorKey = r.ColorKey, IconKey = r.IconKey,
        ScheduleType = (ScheduleType)r.ScheduleType, WeekdaysMask = (WeekdayMask)r.WeekdaysMask,
        StartDate = Fmt.PD(r.StartDate), SortOrder = r.SortOrder, IsArchived = r.IsArchived != 0,
        CreatedAt = Fmt.PI(r.CreatedAt), UpdatedAt = Fmt.PI(r.UpdatedAt),
        Reminders = rem.Select(x => new Reminder(Guid.Parse(x.Id), Fmt.PT(x.Time), x.IsEnabled != 0)).OrderBy(x => x.Time).ToList(),
        ArchivePeriods = per.Select(x => new ArchivePeriod(Guid.Parse(x.Id), Fmt.PD(x.From), x.To is null ? null : Fmt.PD(x.To))).OrderBy(x => x.From).ToList()
    };
}

public sealed class CheckInRepository(DHabitDatabase db) : ICheckInRepository
{
    public Task<IReadOnlyList<CheckIn>> GetForHabitAsync(Guid habitId) =>
        Query("SELECT * FROM CheckIn WHERE HabitId = ? ORDER BY Date", Fmt.G(habitId));

    public Task<IReadOnlyList<CheckIn>> GetAllAsync() => Query("SELECT * FROM CheckIn ORDER BY Date");

    public Task<IReadOnlyList<CheckIn>> GetRangeAsync(DateOnly from, DateOnly to) =>
        Query("SELECT * FROM CheckIn WHERE Date >= ? AND Date <= ? ORDER BY Date", Fmt.D(from), Fmt.D(to));

    public Task SetAsync(Guid habitId, DateOnly date, CheckInStatus? status)
    {
        db.InTransaction(c =>
        {
            if (status is null) c.Execute("DELETE FROM CheckIn WHERE HabitId = ? AND Date = ?", Fmt.G(habitId), Fmt.D(date));
            else Upsert(c, habitId, date, status.Value, DateTimeOffset.Now);
        });
        return Task.CompletedTask;
    }

    internal static void Upsert(SQLite.SQLiteConnection c, Guid habitId, DateOnly date, CheckInStatus status, DateTimeOffset createdAt) =>
        c.Execute(@"INSERT INTO CheckIn(Id,HabitId,Date,Status,CreatedAt) VALUES(?,?,?,?,?)
                    ON CONFLICT(HabitId, Date) DO UPDATE SET Status = excluded.Status",
            Fmt.G(Guid.NewGuid()), Fmt.G(habitId), Fmt.D(date), (int)status, Fmt.I(createdAt));

    Task<IReadOnlyList<CheckIn>> Query(string sql, params object[] args) =>
        Task.FromResult<IReadOnlyList<CheckIn>>(db.Run(c => c.Query<CheckInRow>(sql, args).Select(r =>
            new CheckIn(Guid.Parse(r.Id), Guid.Parse(r.HabitId), Fmt.PD(r.Date), (CheckInStatus)r.Status, Fmt.PI(r.CreatedAt))).ToList()));
}

public sealed class SettingsRepository(DHabitDatabase db) : ISettingsRepository
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public Task<AppSettings> GetAsync() => Task.FromResult(db.Run(c =>
    {
        var row = c.Query<SettingsRow>("SELECT Json FROM AppSettings WHERE Id = 1").FirstOrDefault();
        if (row is null) return new AppSettings();
        try { return JsonSerializer.Deserialize<AppSettings>(row.Json, Json) ?? new AppSettings(); }
        catch (JsonException) { return new AppSettings(); }
    }));

    public Task SaveAsync(AppSettings s)
    {
        db.InTransaction(c =>
        {
            c.Execute("INSERT INTO AppSettings(Id, Json) VALUES(1, ?) ON CONFLICT(Id) DO UPDATE SET Json = excluded.Json",
                JsonSerializer.Serialize(s, Json));
            c.Execute(@"INSERT INTO WidgetConfig(Id, DayStartsAt, FirstDayOfWeek) VALUES(1, ?, ?)
                        ON CONFLICT(Id) DO UPDATE SET DayStartsAt = excluded.DayStartsAt, FirstDayOfWeek = excluded.FirstDayOfWeek",
                Fmt.T(s.DayStartsAt), (int)s.FirstDayOfWeek);
        });
        return Task.CompletedTask;
    }
}

public sealed record DataServices(
    DHabitDatabase Database, IHabitRepository Habits, ICheckInRepository CheckIns, ISettingsRepository Settings);

/// <summary>Construye los repositorios sin MAUI (p. ej. widget de Android).</summary>
public static class DHabitDataFactory
{
    public static DataServices Create(string dbPath)
    {
        var db = new DHabitDatabase(dbPath);
        return new DataServices(db, new HabitRepository(db), new CheckInRepository(db), new SettingsRepository(db));
    }
}
