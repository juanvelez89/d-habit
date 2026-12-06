using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DHabit.App.Controls;
using DHabit.App.Services;
using DHabit.Core;
using DHabit.Core.Domain;
using DHabit.Core.Stats;

namespace DHabit.App.ViewModels;

public partial class HabitDetailViewModel : ObservableObject, IQueryAttributable
{
    readonly HabitService _svc;
    Guid _id;
    DateOnly _month;
    DayOfWeek _firstDay = DayOfWeek.Monday;

    [ObservableProperty] string _name = "";
    [ObservableProperty] string? _description;
    [ObservableProperty] bool _hasDescription;
    [ObservableProperty] string _scheduleText = "";
    [ObservableProperty] string _colorKey = "moss";
    [ObservableProperty] string _streakNumber = "0";
    [ObservableProperty] string _bestText = "";
    [ObservableProperty] string _percent30 = "—";
    [ObservableProperty] string _percentAll = "—";
    [ObservableProperty] string _totalDone = "0";
    [ObservableProperty] IReadOnlyList<DayCellVm?> _weekCells = Array.Empty<DayCellVm?>();
    [ObservableProperty] IReadOnlyList<DayCellVm?> _monthCells = Array.Empty<DayCellVm?>();
    [ObservableProperty] IReadOnlyList<string> _headers = Array.Empty<string>();
    [ObservableProperty] string _monthTitle = "";
    [ObservableProperty] bool _canGoNext;
    [ObservableProperty] bool _canGoPrev;
    [ObservableProperty] bool _canRestToday;
    [ObservableProperty] string _restLabel = "";
    [ObservableProperty] bool _isArchived;

    Action? _handler;

    public HabitDetailViewModel(HabitService svc) => _svc = svc;

    public void Attach()
    {
        _handler ??= () => MainThread.BeginInvokeOnMainThread(async () => { if (_id != Guid.Empty) await LoadAsync(); });
        _svc.Changed -= _handler;
        _svc.Changed += _handler;
    }

    public void Detach()
    {
        if (_handler is not null) _svc.Changed -= _handler;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var v) && Guid.TryParse(v?.ToString(), out var id)) _id = id;
    }

    public async Task LoadAsync()
    {
        var snap = await _svc.GetSnapshotAsync(_id);
        if (snap is null) { await Shell.Current.GoToAsync(".."); return; }
        var settings = await _svc.GetSettingsAsync();
        _firstDay = settings.FirstDayOfWeek;
        if (_month == default) _month = new DateOnly(snap.Today.Year, snap.Today.Month, 1);

        var h = snap.Habit;
        Name = h.Name;
        Description = h.Description;
        HasDescription = !string.IsNullOrWhiteSpace(h.Description);
        ScheduleText = Loc.ScheduleText(h);
        ColorKey = h.ColorKey;
        IsArchived = h.IsArchived;

        var streak = snap.Streak;
        StreakNumber = streak.Current.ToString();
        BestText = Loc.T(streak.Current == 1 ? "detail_best_one" : "detail_best", streak.Best);
        Percent30 = Pct(StatsService.LastDays(snap.Schedule, snap.CheckIns, snap.Today, 30));
        PercentAll = Pct(StatsService.AllTime(snap.Schedule, snap.CheckIns, snap.Today));
        TotalDone = StatsService.TotalDone(snap.CheckIns).ToString();

        Headers = Enumerable.Range(0, 7).Select(i => Loc.WeekdayLetter((DayOfWeek)(((int)_firstDay + i) % 7))).ToList();
        var weekStart = StatsService.StartOfWeek(snap.Today, _firstDay);
        WeekCells = Enumerable.Range(0, 7).Select(i => (DayCellVm?)CellFactory.Cell(snap, weekStart.AddDays(i), true)).ToList();

        BuildMonth(snap);
        var todayState = snap.StateOn(snap.Today);
        CanRestToday = snap.ScheduledToday && !IsArchived;
        RestLabel = todayState == DayState.Rest ? Loc.T("undo_rest") : Loc.T("rest_today");
    }

    void BuildMonth(HabitSnapshot snap)
    {
        var first = _month;
        MonthTitle = Loc.Culture.TextInfo.ToTitleCase(first.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", Loc.Culture));
        int lead = ((int)first.DayOfWeek - (int)_firstDay + 7) % 7;
        int days = DateTime.DaysInMonth(first.Year, first.Month);
        var cells = new List<DayCellVm?>();
        for (int i = 0; i < lead; i++) cells.Add(null);
        for (int d = 0; d < days; d++) cells.Add(CellFactory.Cell(snap, first.AddDays(d), true));
        MonthCells = cells;
        CanGoNext = first < new DateOnly(snap.Today.Year, snap.Today.Month, 1);
        CanGoPrev = first > new DateOnly(snap.Habit.StartDate.Year, snap.Habit.StartDate.Month, 1);
    }

    static string Pct(Completion c) => c.Percent is double p ? $"{Math.Round(p):0}%" : "—";

    [RelayCommand]
    async Task PrevMonth() { _month = _month.AddMonths(-1); await LoadAsync(); }

    [RelayCommand]
    async Task NextMonth() { _month = _month.AddMonths(1); await LoadAsync(); }

    /// <summary>Sin marca → hecho → descanso (si procede) → sin marca.</summary>
    [RelayCommand]
    async Task TapDay(DayCellVm cell)
    {
        if (!cell.Tappable) return;
        Dialogs.Haptic();
        try
        {
            switch (cell.State)
            {
                case DayState.Done or DayState.TodayDone or DayState.Extra:
                    if (cell.State != DayState.Extra && await _svc.CanRestAsync(_id, cell.Date))
                        await _svc.ToggleRestAsync(_id, cell.Date);
                    else
                        await _svc.ToggleDoneAsync(_id, cell.Date);
                    break;
                case DayState.Rest:
                    await _svc.ToggleRestAsync(_id, cell.Date);
                    break;
                default:
                    await _svc.ToggleDoneAsync(_id, cell.Date);
                    break;
            }
        }
        catch (InvalidDayException ex) { await Dialogs.InfoAsync(ex.Message); }
        catch (RestLimitException) { await Dialogs.InfoAsync(Loc.T("rest_limit")); }
    }

    [RelayCommand]
    async Task RestToday()
    {
        try { await _svc.ToggleRestAsync(_id, await _svc.TodayAsync()); }
        catch (RestLimitException) { await Dialogs.InfoAsync(Loc.T("rest_limit")); }
        catch (InvalidDayException ex) { await Dialogs.InfoAsync(ex.Message); }
    }

    [RelayCommand]
    Task EditHabit() => Shell.Current.GoToAsync($"{nameof(Features.HabitEditorPage)}?id={_id}");

    [RelayCommand]
    async Task ArchiveHabit()
    {
        await _svc.ArchiveAsync(_id);
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    async Task DeleteHabit()
    {
        if (!await Dialogs.ConfirmAsync(Loc.T("delete_title"), Loc.T("delete_body"), Loc.T("delete"), Loc.T("cancel"))) return;
        var id = _id; _id = Guid.Empty;
        await _svc.DeleteAsync(id);
        await Shell.Current.GoToAsync("..");
    }
}

public partial class ReminderItemVm : ObservableObject
{
    [ObservableProperty] TimeSpan _time = new(21, 0, 0);
    [ObservableProperty] bool _enabled = true;
    public Guid Id { get; init; } = Guid.NewGuid();
}

public partial class DayToggleVm : ObservableObject
{
    public DayOfWeek Day { get; init; }
    public string Letter => Loc.WeekdayLetter(Day);
    public string FullName => Loc.WeekdayName(Day);
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Background))] bool _selected;
    public Color Background => Selected ? Tokens.Moss : Colors.Transparent;
    public Color Foreground => Selected ? Tokens.OnMoss : Tokens.InkMuted;
    partial void OnSelectedChanged(bool value) => OnPropertyChanged(nameof(Foreground));
}

public partial class ColorChoiceVm : ObservableObject
{
    public string Key { get; init; } = "";
    public Color Fill => Tokens.Habit(Key);
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Stroke))] bool _selected;
    public Color Stroke => Selected ? Tokens.Ink : Colors.Transparent;
}

public partial class HabitEditorViewModel : ObservableObject, IQueryAttributable
{
    readonly HabitService _svc;
    readonly ReminderScheduler _reminders;
    Habit? _existing;

    [ObservableProperty] string _title = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] string _name = "";
    [ObservableProperty] string _description = "";
    [ObservableProperty] string? _nameError;
    [ObservableProperty] string? _daysError;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] bool _isDaily = true;
    [ObservableProperty] DateTime _startDate = DateTime.Today;
    [ObservableProperty] string _colorKey = "moss";
    [ObservableProperty] bool _isNew = true;
    [ObservableProperty] string? _notice;

    public DateTime MaxStartDate { get; } = DateTime.Today.AddDays(1);
    public bool IsWeekdays => !IsDaily;
    public ObservableCollection<DayToggleVm> Days { get; } = new();
    public ObservableCollection<ColorChoiceVm> Colors { get; } = new();
    public ObservableCollection<ReminderItemVm> Reminders { get; } = new();

    public bool CanSave => HabitService.ValidateName(Name) is null && (IsDaily || Days.Any(d => d.Selected));

    public HabitEditorViewModel(HabitService svc, ReminderScheduler reminders)
    {
        _svc = svc;
        _reminders = reminders;
        foreach (var d in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })
        {
            var t = new DayToggleVm { Day = d, Selected = true };
            t.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(DayToggleVm.Selected)) { OnPropertyChanged(nameof(CanSave)); Validate(); } };
            Days.Add(t);
        }
        foreach (var k in Tokens.HabitColorKeys) Colors.Add(new ColorChoiceVm { Key = k, Selected = k == "moss" });
        Title = Loc.T("editor_new");
    }

    partial void OnIsDailyChanged(bool value) { OnPropertyChanged(nameof(IsWeekdays)); Validate(); }
    partial void OnNameChanged(string value) => Validate();

    void Validate()
    {
        NameError = Name.Length == 0 ? null : HabitService.ValidateName(Name) switch
        {
            "required" => Loc.T("name_required"),
            "too-long" => Loc.T("name_too_long"),
            _ => null
        };
        DaysError = !IsDaily && !Days.Any(d => d.Selected) ? Loc.T("pick_days") : null;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("name", out var n) && n is string s && _existing is null) Name = Uri.UnescapeDataString(s);
        if (query.TryGetValue("id", out var v) && Guid.TryParse(v?.ToString(), out var id))
            _ = LoadAsync(id);
    }

    async Task LoadAsync(Guid id)
    {
        var snap = await _svc.GetSnapshotAsync(id);
        if (snap is null) return;
        var h = _existing = snap.Habit;
        IsNew = false;
        Title = Loc.T("editor_edit");
        Name = h.Name;
        Description = h.Description ?? "";
        IsDaily = h.ScheduleType == ScheduleType.Daily;
        foreach (var d in Days) d.Selected = (h.WeekdaysMask & WeekdayMaskExtensions.FromDayOfWeek(d.Day)) != 0;
        StartDate = h.StartDate.ToDateTime(TimeOnly.MinValue);
        SelectColor(h.ColorKey);
        Reminders.Clear();
        foreach (var r in h.Reminders) Reminders.Add(new ReminderItemVm { Id = r.Id, Time = r.Time.ToTimeSpan(), Enabled = r.IsEnabled });
    }

    void SelectColor(string key)
    {
        ColorKey = key;
        foreach (var c in Colors) c.Selected = c.Key == key;
    }

    [RelayCommand] void PickColor(ColorChoiceVm c) => SelectColor(c.Key);
    [RelayCommand] void ToggleDay(DayToggleVm d) => d.Selected = !d.Selected;
    [RelayCommand] void AddReminder() => Reminders.Add(new ReminderItemVm());
    [RelayCommand] void RemoveReminder(ReminderItemVm r) => Reminders.Remove(r);

    [RelayCommand]
    async Task Save()
    {
        Validate();
        if (!CanSave) return;
        var h = _existing ?? new Habit();
        h.Name = Name;
        h.Description = Description;
        h.ColorKey = ColorKey;
        h.ScheduleType = IsDaily ? ScheduleType.Daily : ScheduleType.Weekdays;
        h.WeekdaysMask = IsDaily ? WeekdayMask.All
            : Days.Where(d => d.Selected).Aggregate(WeekdayMask.None, (m, d) => m | WeekdayMaskExtensions.FromDayOfWeek(d.Day));
        h.StartDate = DateOnly.FromDateTime(StartDate);
        h.Reminders = Reminders.Select(r => new Reminder(r.Id, TimeOnly.FromTimeSpan(r.Time), r.Enabled)).ToList();

        if (h.Reminders.Any(r => r.IsEnabled) && !await _reminders.AreEnabledAsync())
        {
            if (!await _reminders.EnsurePermissionAsync()) await Dialogs.InfoAsync(Loc.T("notif_denied"));
        }

        try { await _svc.SaveHabitAsync(h); }
        catch (HabitLimitException) { await Dialogs.InfoAsync(Loc.T("habit_limit")); return; }
        catch (ArgumentException ex) { await Dialogs.InfoAsync(ex.Message); return; }
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand] Task Cancel() => Shell.Current.GoToAsync("..");
}

