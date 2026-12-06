using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DHabit.App.Controls;
using DHabit.App.Services;
using DHabit.Core;
using DHabit.Core.Backup;
using DHabit.Core.Domain;
using DHabit.Core.Stats;

namespace DHabit.App.ViewModels;

public sealed record HabitChoice(Guid Id, string Name, string ColorKey)
{
    public override string ToString() => Name;
}

public partial class StatsViewModel : ObservableObject
{
    readonly HabitService _svc;
    bool _loading;

    [ObservableProperty] bool _hasData;
    [ObservableProperty] IReadOnlyList<double?> _weekValues = Array.Empty<double?>();
    [ObservableProperty] IReadOnlyList<string> _weekLabels = Array.Empty<string>();
    [ObservableProperty] string _percent30 = "—";
    [ObservableProperty] string _bestStreakText = "—";
    [ObservableProperty] string _bestStreakHabit = "";
    [ObservableProperty] IReadOnlyList<HabitChoice> _choices = Array.Empty<HabitChoice>();
    [ObservableProperty] HabitChoice? _selected;
    [ObservableProperty] IReadOnlyList<DayCellVm?> _heatmap = Array.Empty<DayCellVm?>();
    [ObservableProperty] IReadOnlyList<double?> _weekdayValues = Array.Empty<double?>();
    [ObservableProperty] IReadOnlyList<string> _weekdayLabels = Array.Empty<string>();
    [ObservableProperty] IReadOnlyList<double?> _weeklyValues = Array.Empty<double?>();
    [ObservableProperty] string _colorKey = "moss";

    public StatsViewModel(HabitService svc)
    {
        _svc = svc;
        _svc.Changed += () => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());
    }

    partial void OnSelectedChanged(HabitChoice? value)
    {
        if (!_loading) _ = LoadHabitAsync();
    }

    public async Task LoadAsync()
    {
        _loading = true;
        try
        {
            var snaps = await _svc.GetSnapshotsAsync();
            HasData = snaps.Count > 0;
            var settings = await _svc.GetSettingsAsync();
            var first = settings.FirstDayOfWeek;
            if (!HasData) { Choices = Array.Empty<HabitChoice>(); Selected = null; return; }

            var today = snaps[0].Today;
            var weekStart = StatsService.StartOfWeek(today, first);
            var vals = new List<double?>(); var labels = new List<string>();
            for (int i = 0; i < 7; i++)
            {
                var d = weekStart.AddDays(i);
                labels.Add(Loc.WeekdayLetter(d.DayOfWeek));
                if (d > today) { vals.Add(null); continue; }
                int done = 0, total = 0;
                foreach (var s in snaps)
                {
                    if (!s.Schedule.IsScheduled(d)) continue;
                    var st = s.StatusOn(d);
                    if (st == CheckInStatus.Rest) continue;
                    if (st == CheckInStatus.Done) { done++; total++; }
                    else if (d != today) total++;
                }
                vals.Add(total == 0 ? null : 100.0 * done / total);
            }
            WeekValues = vals; WeekLabels = labels;

            int d30 = 0, t30 = 0;
            foreach (var s in snaps)
            {
                var c = StatsService.LastDays(s.Schedule, s.CheckIns, today, 30);
                d30 += c.Done; t30 += c.Total;
            }
            Percent30 = t30 == 0 ? "—" : $"{Math.Round(100.0 * d30 / t30):0}%";

            var best = snaps.Select(s => (s, r: s.Streak)).OrderByDescending(x => x.r.Best).First();
            BestStreakText = Loc.Days(best.r.Best);
            BestStreakHabit = best.r.Best > 0 ? best.s.Habit.Name : "";

            var keep = Selected?.Id;
            Choices = snaps.Select(s => new HabitChoice(s.Habit.Id, s.Habit.Name, s.Habit.ColorKey)).ToList();
            Selected = Choices.FirstOrDefault(c => c.Id == keep) ?? Choices[0];
        }
        finally { _loading = false; }
        await LoadHabitAsync();
    }

    async Task LoadHabitAsync()
    {
        if (Selected is null) return;
        var snap = await _svc.GetSnapshotAsync(Selected.Id);
        if (snap is null) return;
        var settings = await _svc.GetSettingsAsync();
        var first = settings.FirstDayOfWeek;
        ColorKey = snap.Habit.ColorKey;

        const int weeks = 12;
        var start = StatsService.StartOfWeek(snap.Today, first).AddDays(-7 * (weeks - 1));
        var cells = new List<DayCellVm?>();
        for (int w = 0; w < weeks; w++)
            for (int i = 0; i < 7; i++)
            {
                var d = start.AddDays(7 * w + i);
                cells.Add(CellFactory.Cell(snap, d, false));
            }
        Heatmap = cells;

        var byDay = StatsService.ByWeekday(snap.Schedule, snap.CheckIns, snap.Today);
        var order = Enumerable.Range(0, 7).Select(i => (DayOfWeek)(((int)first + i) % 7)).ToList();
        WeekdayValues = order.Select(d => byDay[d].Percent).ToList();
        WeekdayLabels = order.Select(Loc.WeekdayLetter).ToList();
        WeeklyValues = StatsService.Weekly(snap.Schedule, snap.CheckIns, snap.Today, first, weeks).Select(c => c.Percent).ToList();
    }
}

public sealed record Option(string Label, int Value)
{
    public override string ToString() => Label;
}

public partial class SettingsViewModel : ObservableObject
{
    readonly HabitService _svc;
    readonly BackupService _backup;
    AppSettings _settings = new();
    bool _loading;

    public IReadOnlyList<Option> Themes { get; private set; } = Array.Empty<Option>();
    public IReadOnlyList<Option> FirstDays { get; private set; } = Array.Empty<Option>();
    public IReadOnlyList<Option> Languages { get; } = new[] { new Option("Español", 0), new Option("English", 1) };

    [ObservableProperty] Option? _theme;
    [ObservableProperty] Option? _firstDay;
    [ObservableProperty] Option? _language;
    [ObservableProperty] TimeSpan _dayEnds;
    [ObservableProperty] string _lastBackup = "";
    [ObservableProperty] string _version = "";

    public SettingsViewModel(HabitService svc, BackupService backup)
    {
        _svc = svc;
        _backup = backup;
    }

    public async Task LoadAsync()
    {
        _loading = true;
        _settings = await _svc.GetSettingsAsync();
        Themes = new[] { new Option(Loc.T("theme_system"), 0), new Option(Loc.T("theme_light"), 1), new Option(Loc.T("theme_dark"), 2) };
        FirstDays = new[] { new Option(Loc.T("monday"), (int)DayOfWeek.Monday), new Option(Loc.T("sunday"), (int)DayOfWeek.Sunday) };
        OnPropertyChanged(nameof(Themes)); OnPropertyChanged(nameof(FirstDays));
        Theme = Themes[(int)_settings.Theme];
        FirstDay = FirstDays.First(f => f.Value == (int)_settings.FirstDayOfWeek);
        Language = Languages[Loc.Language == "es" ? 0 : 1];
        DayEnds = _settings.DayStartsAt.ToTimeSpan();
        LastBackup = Loc.T("last_backup", _settings.LastBackupAt is { } d ? d.LocalDateTime.ToString("g", Loc.Culture) : Loc.T("never"));
        Version = Loc.T("version", BackupService.AppVersion);
        _loading = false;
    }

    async Task SaveAsync(Action<AppSettings> change)
    {
        if (_loading) return;
        change(_settings);
        await _svc.SaveSettingsAsync(_settings);
    }

    partial void OnThemeChanged(Option? value)
    {
        if (value is null || _loading) return;
        ThemeService.Apply((ThemeSetting)value.Value);
        _ = SaveAsync(s => s.Theme = (ThemeSetting)value.Value);
    }

    partial void OnFirstDayChanged(Option? value)
    {
        if (value is null) return;
        _ = SaveAsync(s => s.FirstDayOfWeek = (DayOfWeek)value.Value);
    }

    partial void OnDayEndsChanged(TimeSpan value) => _ = SaveAsync(s => s.DayStartsAt = TimeOnly.FromTimeSpan(value));

    partial void OnLanguageChanged(Option? value)
    {
        if (value is null || _loading) return;
        var lang = value.Value == 0 ? "es" : "en";
        if (lang == Loc.Language) return;
        _ = ChangeLanguageAsync(lang);
    }

    async Task ChangeLanguageAsync(string lang)
    {
        await SaveAsync(s => s.Language = lang);
        Loc.SetLanguage(lang);
        if (Application.Current?.Windows.FirstOrDefault() is { } w)
            w.Page = new AppShell();
    }

    [RelayCommand]
    async Task Export()
    {
        try
        {
            var path = await _backup.ExportAsync();
            await LoadAsync();
            if (path is not null) await Dialogs.InfoAsync($"{Loc.T("export_done")}\n{path}");
        }
        catch (Exception) { await Dialogs.InfoAsync(Loc.T("error")); }
    }

    [RelayCommand]
    async Task Import()
    {
        try
        {
            var picked = await _backup.PickAsync();
            if (picked is null) return;
            var (doc, summary) = picked.Value;
            var msg = Loc.T("import_summary", summary.Habits, summary.CheckIns, summary.ExportedAt.LocalDateTime.ToString("d", Loc.Culture))
                      + "\n\n" + Loc.T("import_note");
            if (!await Dialogs.ConfirmAsync(Loc.T("import_title"), msg, Loc.T("replace_all"), Loc.T("cancel"))) return;
            await _backup.ImportAsync(doc);
            var imported = await _svc.GetSettingsAsync();
            ThemeService.Apply(imported.Theme);
            Loc.SetLanguage(imported.Language);
            if (Application.Current?.Windows.FirstOrDefault() is { } w) w.Page = new AppShell();
            await Dialogs.InfoAsync(Loc.T("import_done"));
        }
        catch (BackupException ex) { await Dialogs.InfoAsync(ex.Message); }
        catch (Exception) { await Dialogs.InfoAsync(Loc.T("error")); }
    }

    [RelayCommand]
    async Task DeleteAll()
    {
        if (!await Dialogs.ConfirmAsync(Loc.T("delete_all_1"), Loc.T("delete_all_1_body"), Loc.T("delete_all"), Loc.T("cancel"))) return;
        if (!await Dialogs.ConfirmAsync(Loc.T("delete_all_2"), Loc.T("delete_all_2_body"), Loc.T("delete"), Loc.T("cancel"))) return;
        await _svc.DeleteAllAsync();
        await LoadAsync();
    }

    [RelayCommand] Task OpenArchived() => Shell.Current.GoToAsync(nameof(Features.ArchivedPage));
    [RelayCommand] Task OpenAbout() => Shell.Current.GoToAsync(nameof(Features.AboutPage));
}

public partial class ArchivedViewModel : ObservableObject
{
    readonly HabitService _svc;
    public ObservableCollection<HabitRowVm> Items { get; } = new();
    [ObservableProperty] bool _isEmpty;

    public ArchivedViewModel(HabitService svc) => _svc = svc;

    public async Task LoadAsync()
    {
        Items.Clear();
        foreach (var s in await _svc.GetSnapshotsAsync(archived: true)) Items.Add(new HabitRowVm(s));
        IsEmpty = Items.Count == 0;
    }

    [RelayCommand]
    async Task Restore(HabitRowVm row)
    {
        try { await _svc.RestoreAsync(row.Id); await LoadAsync(); }
        catch (HabitLimitException) { await Dialogs.InfoAsync(Loc.T("habit_limit")); }
    }

    [RelayCommand]
    async Task Delete(HabitRowVm row)
    {
        if (!await Dialogs.ConfirmAsync(Loc.T("delete_title"), Loc.T("delete_body"), Loc.T("delete"), Loc.T("cancel"))) return;
        await _svc.DeleteAsync(row.Id);
        await LoadAsync();
    }
}

public partial class OnboardingViewModel : ObservableObject
{
    readonly HabitService _svc;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsStep1), nameof(IsStep2), nameof(IsStep3), nameof(IsLast), nameof(Dot1), nameof(Dot2), nameof(Dot3))] int _step = 1;

    public bool IsStep1 => Step == 1;
    public bool IsStep2 => Step == 2;
    public bool IsStep3 => Step == 3;
    public bool IsLast => Step == 3;
    public Color Dot1 => Step == 1 ? Tokens.Ember : Tokens.Line;
    public Color Dot2 => Step == 2 ? Tokens.Ember : Tokens.Line;
    public Color Dot3 => Step == 3 ? Tokens.Ember : Tokens.Line;

    public IReadOnlyList<string> Suggestions { get; } = new[] { "sug_read", "sug_water", "sug_walk", "sug_meditate" };

    public OnboardingViewModel(HabitService svc) => _svc = svc;

    [RelayCommand] void Next() { if (Step < 3) Step++; }

    async Task FinishAsync()
    {
        var s = await _svc.GetSettingsAsync();
        s.OnboardingDone = true;
        s.Language = Loc.Language;
        await _svc.SaveSettingsAsync(s);
        if (Application.Current?.Windows.FirstOrDefault() is { } w) w.Page = new AppShell();
    }

    [RelayCommand]
    async Task Skip() => await FinishAsync();

    [RelayCommand]
    async Task Suggest(string key)
    {
        await _svc.SaveHabitAsync(new Habit
        {
            Name = Loc.T(key),
            StartDate = await _svc.TodayAsync(),
            ColorKey = "moss"
        });
        await FinishAsync();
    }

    [RelayCommand]
    async Task CreateMine()
    {
        await FinishAsync();
        await Shell.Current.GoToAsync(nameof(Features.HabitEditorPage));
    }
}
