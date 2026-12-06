using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using DHabit.Core.Domain;

namespace DHabit.Core.Backup;

public sealed class BackupDocument
{
    public string Format { get; set; } = BackupSerializer.FormatName;
    public int Version { get; set; } = BackupSerializer.CurrentVersion;
    public DateTimeOffset ExportedAt { get; set; }
    public BackupApp App { get; set; } = new();
    public BackupSettings Settings { get; set; } = new();
    public List<BackupHabit> Habits { get; set; } = new();
}

public sealed class BackupApp { public string Version { get; set; } = "1.0.0"; public string Platform { get; set; } = ""; }

public sealed class BackupSettings
{
    public string Theme { get; set; } = "system";
    public string FirstDayOfWeek { get; set; } = "monday";
    public string DayStartsAt { get; set; } = "00:00";
    public string Language { get; set; } = "es";
}

public sealed class BackupSchedule
{
    public string Type { get; set; } = "daily";
    public List<string> Days { get; set; } = new();
    public string StartDate { get; set; } = "";
}

public sealed class BackupArchivePeriod { public string From { get; set; } = ""; public string? To { get; set; } }
public sealed class BackupReminder { public string Id { get; set; } = ""; public string Time { get; set; } = ""; public bool Enabled { get; set; } }
public sealed class BackupCheckIn { public string Date { get; set; } = ""; public string Status { get; set; } = "done"; }

public sealed class BackupHabit
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string ColorKey { get; set; } = "moss";
    public string? IconKey { get; set; }
    public BackupSchedule Schedule { get; set; } = new();
    public int SortOrder { get; set; }
    public bool IsArchived { get; set; }
    public List<BackupArchivePeriod> ArchivePeriods { get; set; } = new();
    public List<BackupReminder> Reminders { get; set; } = new();
    public List<BackupCheckIn> CheckIns { get; set; } = new();
}

public sealed record BackupSummary(int Habits, int CheckIns, DateTimeOffset ExportedAt);

public sealed class BackupException(string message) : Exception(message);

public sealed record ImportedData(AppSettings Settings, List<Habit> Habits, List<CheckIn> CheckIns);

public static class BackupSerializer
{
    public const string FormatName = "d-habit-backup";
    public const int CurrentVersion = 1;

    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    static readonly string[] DayKeys = { "mon", "tue", "wed", "thu", "fri", "sat", "sun" };
    static readonly WeekdayMask[] DayMasks =
    {
        WeekdayMask.Monday, WeekdayMask.Tuesday, WeekdayMask.Wednesday, WeekdayMask.Thursday,
        WeekdayMask.Friday, WeekdayMask.Saturday, WeekdayMask.Sunday
    };

    static string D(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static DateOnly PD(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    static string T(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
    static TimeOnly PT(string s) => TimeOnly.ParseExact(s, "HH:mm", CultureInfo.InvariantCulture);

    public static string Serialize(
        AppSettings settings, IEnumerable<Habit> habits, IEnumerable<CheckIn> checkIns,
        DateTimeOffset exportedAt, string appVersion = "1.0.0", string platform = "")
    {
        var byHabit = checkIns.GroupBy(c => c.HabitId).ToDictionary(g => g.Key, g => g.OrderBy(c => c.Date).ToList());
        var doc = new BackupDocument
        {
            ExportedAt = exportedAt,
            App = new BackupApp { Version = appVersion, Platform = platform },
            Settings = new BackupSettings
            {
                Theme = settings.Theme.ToString().ToLowerInvariant(),
                FirstDayOfWeek = settings.FirstDayOfWeek.ToString().ToLowerInvariant(),
                DayStartsAt = T(settings.DayStartsAt),
                Language = settings.Language
            },
            Habits = habits.OrderBy(h => h.SortOrder).Select(h => new BackupHabit
            {
                Id = h.Id.ToString("D"),
                Name = h.Name, Description = h.Description, ColorKey = h.ColorKey, IconKey = h.IconKey,
                Schedule = new BackupSchedule
                {
                    Type = h.ScheduleType == ScheduleType.Daily ? "daily" : "weekdays",
                    Days = Enumerable.Range(0, 7).Where(i => (h.WeekdaysMask & DayMasks[i]) != 0).Select(i => DayKeys[i]).ToList(),
                    StartDate = D(h.StartDate)
                },
                SortOrder = h.SortOrder, IsArchived = h.IsArchived,
                ArchivePeriods = h.ArchivePeriods.Select(p => new BackupArchivePeriod { From = D(p.From), To = p.To is null ? null : D(p.To.Value) }).ToList(),
                Reminders = h.Reminders.Select(r => new BackupReminder { Id = r.Id.ToString("D"), Time = T(r.Time), Enabled = r.IsEnabled }).ToList(),
                CheckIns = byHabit.TryGetValue(h.Id, out var list)
                    ? list.Select(c => new BackupCheckIn { Date = D(c.Date), Status = c.Status == CheckInStatus.Done ? "done" : "rest" }).ToList()
                    : new()
            }).ToList()
        };
        return JsonSerializer.Serialize(doc, Options);
    }

    public static BackupDocument Parse(string json)
    {
        BackupDocument? doc;
        try { doc = JsonSerializer.Deserialize<BackupDocument>(json, Options); }
        catch (JsonException) { throw new BackupException("El archivo no es un backup válido de D-Habit."); }
        if (doc is null || doc.Format != FormatName)
            throw new BackupException("El archivo no es un backup de D-Habit.");
        if (doc.Version > CurrentVersion)
            throw new BackupException("El backup es de una versión más nueva. Actualiza D-Habit para importarlo.");
        if (doc.Version < 1)
            throw new BackupException("Versión de backup no válida.");
        return doc;
    }

    public static BackupSummary Summarize(BackupDocument doc) =>
        new(doc.Habits.Count, doc.Habits.Sum(h => h.CheckIns.Count), doc.ExportedAt);

    public static ImportedData ToDomain(BackupDocument doc, DateTimeOffset now)
    {
        try
        {
            var settings = new AppSettings
            {
                Theme = Enum.TryParse<ThemeSetting>(doc.Settings.Theme, true, out var th) ? th : ThemeSetting.System,
                FirstDayOfWeek = Enum.TryParse<DayOfWeek>(doc.Settings.FirstDayOfWeek, true, out var fd) ? fd : DayOfWeek.Monday,
                DayStartsAt = PT(doc.Settings.DayStartsAt),
                Language = doc.Settings.Language,
                OnboardingDone = true
            };
            var habits = new List<Habit>();
            var checkIns = new List<CheckIn>();
            foreach (var b in doc.Habits)
            {
                var id = Guid.Parse(b.Id);
                var mask = b.Schedule.Days.Aggregate(WeekdayMask.None, (m, k) =>
                {
                    int i = Array.IndexOf(DayKeys, k);
                    return i >= 0 ? m | DayMasks[i] : m;
                });
                habits.Add(new Habit
                {
                    Id = id, Name = b.Name, Description = b.Description, ColorKey = b.ColorKey, IconKey = b.IconKey,
                    ScheduleType = b.Schedule.Type == "weekdays" ? ScheduleType.Weekdays : ScheduleType.Daily,
                    WeekdaysMask = b.Schedule.Type == "weekdays" ? mask : WeekdayMask.All,
                    StartDate = PD(b.Schedule.StartDate), SortOrder = b.SortOrder, IsArchived = b.IsArchived,
                    CreatedAt = now, UpdatedAt = now,
                    Reminders = b.Reminders.Select(r => new Reminder(Guid.Parse(r.Id), PT(r.Time), r.Enabled)).ToList(),
                    ArchivePeriods = b.ArchivePeriods.Select(p => new ArchivePeriod(Guid.NewGuid(), PD(p.From), p.To is null ? null : PD(p.To))).ToList()
                });
                checkIns.AddRange(b.CheckIns
                    .GroupBy(c => c.Date).Select(g => g.Last())
                    .Select(c => new CheckIn(Guid.NewGuid(), id, PD(c.Date), c.Status == "rest" ? CheckInStatus.Rest : CheckInStatus.Done, now)));
            }
            return new ImportedData(settings, habits, checkIns);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or OverflowException)
        {
            throw new BackupException("El backup contiene datos dañados.");
        }
    }
}
