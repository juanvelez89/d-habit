using DHabit.Core.Abstractions;
using DHabit.Core.Reminders;
using DHabit.Core.Time;
#if ANDROID || IOS
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;
#endif

namespace DHabit.App.Services;

public sealed class ReminderScheduler(
    IHabitRepository habits, ICheckInRepository checkIns, ISettingsRepository settings, IClock clock) : IReminderScheduler
{
    public const string ChannelId = "dhabit_reminders";

    public async Task<bool> EnsurePermissionAsync()
    {
#if ANDROID || IOS
        try
        {
            var center = LocalNotificationCenter.Current;
            if (await center.AreNotificationsEnabled()) return true;
            return await center.RequestNotificationPermission();
        }
        catch { return false; }
#else
        await Task.CompletedTask;
        return false;
#endif
    }

    public async Task<bool> AreEnabledAsync()
    {
#if ANDROID || IOS
        try { return await LocalNotificationCenter.Current.AreNotificationsEnabled(); } catch { return false; }
#else
        await Task.CompletedTask;
        return false;
#endif
    }

    public async Task RescheduleAllAsync()
    {
#if ANDROID || IOS
        var center = LocalNotificationCenter.Current;
        center.Clear();
        center.CancelAll();

        var all = await habits.GetAllAsync();
        if (!all.Any(h => !h.IsArchived && h.Reminders.Any(r => r.IsEnabled))) return;
        if (!await center.AreNotificationsEnabled()) return;

        var s = await settings.GetAsync();
        var now = clock.Now;
        var today = LogicalDay.Today(now, s.DayStartsAt);
        var doneToday = (await checkIns.GetRangeAsync(today, today))
            .Where(c => c.Status == Core.Domain.CheckInStatus.Done).Select(c => c.HabitId).ToHashSet();

        var plan = ReminderPlanner.Plan(all, id => doneToday.Contains(id), now, today);
        int n = 1;
        foreach (var p in plan)
        {
            await center.Show(new NotificationRequest
            {
                NotificationId = n++,
                Title = p.HabitName,
                Description = Loc.T("notif_body"),
                Schedule = new NotificationRequestSchedule { NotifyTime = p.At },
                Android = new AndroidOptions { ChannelId = ChannelId }
            });
        }
#else
        await Task.CompletedTask;
#endif
    }
}

public sealed class NoOpWidgetUpdater : IWidgetUpdater
{
    public void Refresh() { }
}

