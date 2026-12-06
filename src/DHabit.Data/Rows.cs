using System.Globalization;
using DHabit.Core.Domain;
using SQLite;

namespace DHabit.Data;

public sealed class HabitRow
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string ColorKey { get; set; } = "moss";
    public string? IconKey { get; set; }
    public int ScheduleType { get; set; }
    public int WeekdaysMask { get; set; }
    public string StartDate { get; set; } = "";
    public int SortOrder { get; set; }
    public int IsArchived { get; set; }
    public string CreatedAt { get; set; } = "";
    public string UpdatedAt { get; set; } = "";
}

public sealed class CheckInRow
{
    public string Id { get; set; } = "";
    public string HabitId { get; set; } = "";
    public string Date { get; set; } = "";
    public int Status { get; set; }
    public string CreatedAt { get; set; } = "";
}

public sealed class ReminderRow
{
    public string Id { get; set; } = "";
    public string HabitId { get; set; } = "";
    public string Time { get; set; } = "";
    public int IsEnabled { get; set; }
}

public sealed class ArchivePeriodRow
{
    public string Id { get; set; } = "";
    public string HabitId { get; set; } = "";
    public string From { get; set; } = "";
    public string? To { get; set; }
}

public sealed class SettingsRow
{
    public string Json { get; set; } = "";
}

internal static class Fmt
{
    public static string D(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static DateOnly PD(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string T(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
    public static TimeOnly PT(string s) => TimeOnly.ParseExact(s, "HH:mm", CultureInfo.InvariantCulture);
    public static string I(DateTimeOffset d) => d.ToString("o", CultureInfo.InvariantCulture);
    public static DateTimeOffset PI(string s) => DateTimeOffset.Parse(s, CultureInfo.InvariantCulture);
    public static string G(Guid g) => g.ToString("D").ToLowerInvariant();
}
