using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DHabit.App.Controls;
using DHabit.App.Services;
using DHabit.Core;
using DHabit.Core.Domain;

namespace DHabit.App.ViewModels;

public static class CellFactory
{
    public static List<DayCellVm> LastDays(HabitSnapshot s, int count = 7)
    {
        var list = new List<DayCellVm>();
        for (int i = count - 1; i >= 0; i--)
        {
            var d = s.Today.AddDays(-i);
            list.Add(Cell(s, d, tappable: false));
        }
        return list;
    }

    public static DayCellVm Cell(HabitSnapshot s, DateOnly d, bool tappable)
    {
        var state = s.StateOn(d);
        bool canTap = tappable && d <= s.Today && d >= s.Habit.StartDate;
        var desc = $"{Loc.WeekdayName(d.DayOfWeek)} {d.Day}, {Loc.StateText(state)}";
        return new DayCellVm(d, state, s.Habit.ColorKey, canTap, desc);
    }
}

public partial class HabitRowVm : ObservableObject
{
    public Guid Id { get; }
    public string Name { get; }
    public string Meta { get; }
    public string StreakText { get; }
    public bool StreakZero { get; }
    public string ColorKey { get; }
    public DayState State { get; }
    public bool IsRest { get; }
    public string RestLabel { get; }
    public string DotDescription { get; }
    public IReadOnlyList<DayCellVm?> Week { get; }

    public HabitRowVm(HabitSnapshot s)
    {
        Id = s.Habit.Id;
        Name = s.Habit.Name;
        ColorKey = s.Habit.ColorKey;
        var rem = s.Habit.Reminders.Where(r => r.IsEnabled).OrderBy(r => r.Time).FirstOrDefault();
        Meta = Loc.ScheduleText(s.Habit) + (rem is null ? "" : " · " + rem.Time.ToString("HH:mm"));
        var streak = s.Streak.Current;
        StreakText = Loc.Days(streak);
        StreakZero = streak == 0;
        State = s.StateOn(s.Today);
        IsRest = State == DayState.Rest;
        RestLabel = IsRest ? Loc.T("undo_rest") : Loc.T("rest_today");
        DotDescription = Loc.T("check_in", Name) + ", " + Loc.StateText(State);
        Week = CellFactory.LastDays(s);
    }
}

public partial class TodayViewModel : ObservableObject
{
    readonly HabitService _svc;

    public ObservableCollection<HabitRowVm> Scheduled { get; } = new();
    public ObservableCollection<HabitRowVm> Others { get; } = new();

    [ObservableProperty] string _dateText = "";
    [ObservableProperty] string _progressText = "";
    [ObservableProperty] double _progressValue;
    [ObservableProperty] bool _isEmpty;
    [ObservableProperty] bool _hasScheduled;
    [ObservableProperty] bool _hasOthers;
    [ObservableProperty] bool _othersExpanded;
    [ObservableProperty] bool _nothingToday;

    public TodayViewModel(HabitService svc)
    {
        _svc = svc;
        _svc.Changed += () => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());
    }

    public async Task LoadAsync()
    {
        var snaps = await _svc.GetSnapshotsAsync();
        var today = snaps.Count > 0 ? snaps[0].Today : await _svc.TodayAsync();

        var sched = snaps.Where(s => s.ScheduledToday || s.StatusOn(today) == CheckInStatus.Rest).ToList();
        var others = snaps.Except(sched).ToList();

        Replace(Scheduled, sched.Select(s => new HabitRowVm(s)));
        Replace(Others, others.Select(s => new HabitRowVm(s)));

        int total = sched.Count(s => s.StatusOn(today) != CheckInStatus.Rest);
        int done = sched.Count(s => s.DoneToday);
        var dateStr = today.ToDateTime(TimeOnly.MinValue).ToString(Loc.Language == "es" ? "dddd, d 'de' MMMM" : "dddd, MMMM d", Loc.Culture);
        DateText = char.ToUpper(dateStr[0], Loc.Culture) + dateStr[1..];
        ProgressText = total == 0 ? (snaps.Count == 0 ? "" : Loc.T("today_none_scheduled")) : (done == total ? Loc.T("today_all_done") : Loc.T("today_progress", done, total));
        ProgressValue = total == 0 ? 0 : (double)done / total;
        IsEmpty = snaps.Count == 0;
        HasScheduled = Scheduled.Count > 0;
        HasOthers = Others.Count > 0;
        NothingToday = snaps.Count > 0 && Scheduled.Count == 0;
    }

    static void Replace(ObservableCollection<HabitRowVm> target, IEnumerable<HabitRowVm> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }

    [RelayCommand]
    async Task Toggle(HabitRowVm row)
    {
        Dialogs.Haptic();
        try { await _svc.ToggleDoneAsync(row.Id, await _svc.TodayAsync()); }
        catch (InvalidDayException ex) { await Dialogs.InfoAsync(ex.Message); }
    }

    [RelayCommand]
    async Task Rest(HabitRowVm row)
    {
        try { await _svc.ToggleRestAsync(row.Id, await _svc.TodayAsync()); }
        catch (RestLimitException) { await Dialogs.InfoAsync(Loc.T("rest_limit")); }
        catch (InvalidDayException ex) { await Dialogs.InfoAsync(ex.Message); }
    }

    [RelayCommand]
    async Task Archive(HabitRowVm row) => await _svc.ArchiveAsync(row.Id);

    [RelayCommand]
    Task Open(HabitRowVm row) => Shell.Current.GoToAsync($"{nameof(Features.HabitDetailPage)}?id={row.Id}");

    [RelayCommand]
    Task Edit(HabitRowVm row) => Shell.Current.GoToAsync($"{nameof(Features.HabitEditorPage)}?id={row.Id}");

    [RelayCommand]
    Task Add() => Shell.Current.GoToAsync(nameof(Features.HabitEditorPage));

    [RelayCommand]
    void ToggleOthers() => OthersExpanded = !OthersExpanded;
}

