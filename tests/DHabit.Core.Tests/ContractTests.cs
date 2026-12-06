using System.Globalization;
using System.Text.Json;
using DHabit.Core.Domain;
using DHabit.Core.Time;
using FluentAssertions;

namespace DHabit.Core.Tests;

/// <summary>Lee tests/contract/schedule-cases.json, el mismo archivo que valida el widget de iOS (Swift).</summary>
public class ContractTests
{
    static readonly string[] DayKeys = { "mon", "tue", "wed", "thu", "fri", "sat", "sun" };
    static readonly WeekdayMask[] DayMasks =
    {
        WeekdayMask.Monday, WeekdayMask.Tuesday, WeekdayMask.Wednesday, WeekdayMask.Thursday,
        WeekdayMask.Friday, WeekdayMask.Saturday, WeekdayMask.Sunday
    };

    public static IEnumerable<object[]> CaseNames()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schedule-cases.json")));
        foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
            yield return new object[] { c.GetProperty("name").GetString()! };
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Case_matches_contract(string name)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schedule-cases.json")));
        var c = doc.RootElement.GetProperty("cases").EnumerateArray().First(x => x.GetProperty("name").GetString() == name);

        var now = DateTime.ParseExact(c.GetProperty("now").GetString()!, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        var startsAt = TimeOnly.ParseExact(c.GetProperty("dayStartsAt").GetString()!, "HH:mm", CultureInfo.InvariantCulture);
        LogicalDay.Today(now, startsAt).Should().Be(DateOnly.ParseExact(c.GetProperty("expectedToday").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture));

        var s = c.GetProperty("schedule");
        var mask = s.GetProperty("days").EnumerateArray().Aggregate(WeekdayMask.None, (m, d) => m | DayMasks[Array.IndexOf(DayKeys, d.GetString())]);
        var type = s.GetProperty("type").GetString() == "weekdays" ? ScheduleType.Weekdays : ScheduleType.Daily;
        var schedule = new HabitSchedule(type, type == ScheduleType.Daily ? WeekdayMask.All : mask,
            DateOnly.ParseExact(s.GetProperty("startDate").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture));

        foreach (var kv in c.GetProperty("scheduled").EnumerateObject())
            schedule.IsScheduled(DateOnly.ParseExact(kv.Name, "yyyy-MM-dd", CultureInfo.InvariantCulture))
                .Should().Be(kv.Value.GetBoolean(), $"{kv.Name} en '{name}'");
    }
}
