using System.Globalization;
using System.Resources;
using DHabit.Core.Domain;

namespace DHabit.App;

public static class Loc
{
    static readonly ResourceManager Rm = new("DHabit.App.Resources.Strings.AppResources", typeof(Loc).Assembly);

    public static CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;
    public static string Language => Culture.TwoLetterISOLanguageName == "es" ? "es" : "en";

    public static void SetLanguage(string lang)
    {
        Culture = new CultureInfo(lang == "es" ? "es" : "en");
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;
    }

    public static string SystemLanguage() =>
        CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "es" ? "es" : "en";

    public static string T(string key) => Rm.GetString(key, Culture) ?? key;
    public static string T(string key, params object[] args) => string.Format(Culture, T(key), args);

    public static string Days(int n) => n == 1 ? T("day_one", n) : T("day_many", n);

    public static string WeekdayLetter(DayOfWeek d) =>
        Culture.DateTimeFormat.AbbreviatedDayNames[(int)d][..1].ToUpper(Culture);

    public static string WeekdayName(DayOfWeek d) => Culture.DateTimeFormat.GetDayName(d);

    public static string StateText(DayState s) => s switch
    {
        DayState.Done => T("st_done"),
        DayState.TodayPending => T("st_today"),
        DayState.TodayDone => T("st_today_done"),
        DayState.Missed => T("st_missed"),
        DayState.Rest => T("st_rest"),
        DayState.Future => T("st_future"),
        DayState.Extra => T("st_extra"),
        _ => T("st_none")
    };

    public static string ScheduleText(Habit h)
    {
        if (h.ScheduleType == ScheduleType.Daily || h.WeekdaysMask == WeekdayMask.All) return T("every_day");
        var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
            .Where(d => (h.WeekdaysMask & WeekdayMaskExtensions.FromDayOfWeek(d)) != 0)
            .Select(d => Culture.DateTimeFormat.AbbreviatedDayNames[(int)d].TrimEnd('.'));
        return string.Join(" ", days);
    }
}

[ContentProperty(nameof(Key))]
public sealed class TExtension : IMarkupExtension<string>
{
    public string Key { get; set; } = "";
    public string ProvideValue(IServiceProvider serviceProvider) => Loc.T(Key);
    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
