using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;
using DHabit.Core;
using DHabit.Core.Abstractions;
using DHabit.Core.Time;
using DHabit.Data;

namespace DHabit.App.Widgets;

/// <summary>
/// Widget de pantalla de inicio: hábitos de hoy con check-in interactivo.
/// Corre sin MAUI inicializado, por eso usa DHabitDataFactory y no el contenedor de DI.
/// </summary>
[BroadcastReceiver(Label = "D-Habit", Exported = true)]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData("android.appwidget.provider", Resource = "@xml/today_widget_info")]
public class TodayWidgetProvider : AppWidgetProvider
{
    public const string ActionToggle = "com.dhabit.app.ACTION_TOGGLE";
    public const string ExtraHabitId = "habitId";

    static readonly int[] Rows = { Resource.Id.row1, Resource.Id.row2, Resource.Id.row3, Resource.Id.row4, Resource.Id.row5, Resource.Id.row6, Resource.Id.row7, Resource.Id.row8 };
    static readonly int[] Names = { Resource.Id.name1, Resource.Id.name2, Resource.Id.name3, Resource.Id.name4, Resource.Id.name5, Resource.Id.name6, Resource.Id.name7, Resource.Id.name8 };
    static readonly int[] Streaks = { Resource.Id.streak1, Resource.Id.streak2, Resource.Id.streak3, Resource.Id.streak4, Resource.Id.streak5, Resource.Id.streak6, Resource.Id.streak7, Resource.Id.streak8 };
    static readonly int[] Dots = { Resource.Id.dot1, Resource.Id.dot2, Resource.Id.dot3, Resource.Id.dot4, Resource.Id.dot5, Resource.Id.dot6, Resource.Id.dot7, Resource.Id.dot8 };

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is not null && intent?.Action == ActionToggle)
        {
            var habitId = intent.GetStringExtra(ExtraHabitId);
            var pending = GoAsync();
            Task.Run(async () =>
            {
                try
                {
                    if (Guid.TryParse(habitId, out var id)) await ToggleAsync(context, id);
                    await RenderAllAsync(context);
                }
                catch (Exception) { }
                finally { pending?.Finish(); }
            });
            return;
        }
        base.OnReceive(context, intent);
    }

    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
    {
        if (context is null || appWidgetManager is null || appWidgetIds is null) return;
        RenderAsync(context, appWidgetManager, appWidgetIds).GetAwaiter().GetResult();
    }

    public override void OnAppWidgetOptionsChanged(Context? context, AppWidgetManager? appWidgetManager, int appWidgetId, Android.OS.Bundle? newOptions)
    {
        base.OnAppWidgetOptionsChanged(context, appWidgetManager, appWidgetId, newOptions);
        if (context is null || appWidgetManager is null) return;
        RenderAsync(context, appWidgetManager, new[] { appWidgetId }).GetAwaiter().GetResult();
    }

    static DataServices Open(Context context) =>
        DHabitDataFactory.Create(System.IO.Path.Combine(context.FilesDir!.AbsolutePath, "dhabit.db3"));

    static async Task ToggleAsync(Context context, Guid habitId)
    {
        var data = Open(context);
        try
        {
            var svc = new HabitService(data.Habits, data.CheckIns, data.Settings, new SystemClock());
            await svc.ToggleDoneAsync(habitId, await svc.TodayAsync());
        }
        finally { data.Database.Dispose(); }
    }

    static Task RenderAllAsync(Context context)
    {
        var mgr = AppWidgetManager.GetInstance(context)!;
        var ids = mgr.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(TodayWidgetProvider))));
        return ids is { Length: > 0 } ? RenderAsync(context, mgr, ids) : Task.CompletedTask;
    }

    static async Task RenderAsync(Context context, AppWidgetManager mgr, int[] ids)
    {
        var data = Open(context);
        try
        {
            var svc = new HabitService(data.Habits, data.CheckIns, data.Settings, new SystemClock());
            var settings = await svc.GetSettingsAsync();
            Loc.SetLanguage(settings.Language);
            var snaps = (await svc.GetSnapshotsAsync()).Where(s => s.ScheduledToday).ToList();
            var counted = snaps.Where(s => s.StatusOn(s.Today) != Core.Domain.CheckInStatus.Rest).ToList();
            int done = counted.Count(s => s.DoneToday), total = counted.Count;

            var launch = context.PackageManager!.GetLaunchIntentForPackage(context.PackageName!);
            var openApp = PendingIntent.GetActivity(context, 0, launch, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

            foreach (var id in ids)
            {
                var options = mgr.GetAppWidgetOptions(id);
                // La app es solo vertical: la altura visible es la máxima (portrait); si no existe, la mínima.
                int maxHeight = options?.GetInt(AppWidgetManager.OptionAppwidgetMaxHeight, 0) ?? 0;
                int minHeight = options?.GetInt(AppWidgetManager.OptionAppwidgetMinHeight, 110) ?? 110;
                int capacity = Math.Clamp((Math.Max(maxHeight, minHeight) - 60) / 44, 1, Rows.Length);

                var rv = new RemoteViews(context.PackageName, Resource.Layout.today_widget);
                rv.SetTextViewText(Resource.Id.title, Loc.T("tab_today"));
                rv.SetTextViewText(Resource.Id.progress, total == 0 ? "" : $"{done}/{total}");
                rv.SetOnClickPendingIntent(Resource.Id.widget_root, openApp);

                bool empty = snaps.Count == 0;
                rv.SetViewVisibility(Resource.Id.empty, empty ? Android.Views.ViewStates.Visible : Android.Views.ViewStates.Gone);
                if (empty) rv.SetTextViewText(Resource.Id.empty, Loc.T("today_none_scheduled"));

                // Primero los pendientes, luego los hechos.
                var ordered = snaps.OrderBy(s => s.DoneToday).ThenBy(s => s.Habit.SortOrder).Take(capacity).ToList();
                for (int i = 0; i < Rows.Length; i++)
                {
                    if (i >= ordered.Count) { rv.SetViewVisibility(Rows[i], Android.Views.ViewStates.Gone); continue; }
                    var s = ordered[i];
                    rv.SetViewVisibility(Rows[i], Android.Views.ViewStates.Visible);
                    rv.SetTextViewText(Names[i], s.Habit.Name);
                    rv.SetTextViewText(Streaks[i], s.Streak.Current > 0 ? Loc.Days(s.Streak.Current) : "");

                    var state = s.StatusOn(s.Today);
                    rv.SetImageViewResource(Dots[i], state switch
                    {
                        Core.Domain.CheckInStatus.Done => Resource.Drawable.widget_dot_done,
                        Core.Domain.CheckInStatus.Rest => Resource.Drawable.widget_dot_rest,
                        _ => Resource.Drawable.widget_dot_pending
                    });
                    rv.SetContentDescription(Dots[i], Loc.T("check_in", s.Habit.Name) + ", " + Loc.StateText(s.StateOn(s.Today)));

                    var toggle = new Intent(context, typeof(TodayWidgetProvider));
                    toggle.SetAction(ActionToggle);
                    toggle.SetData(Android.Net.Uri.Parse("dhabit://toggle/" + s.Habit.Id));
                    toggle.PutExtra(ExtraHabitId, s.Habit.Id.ToString());
                    var pi = PendingIntent.GetBroadcast(context, 0, toggle, PendingIntentFlags.Mutable | PendingIntentFlags.UpdateCurrent);
                    rv.SetOnClickPendingIntent(Dots[i], pi);
                }
                mgr.UpdateAppWidget(id, rv);
            }
        }
        finally { data.Database.Dispose(); }
    }
}

public sealed class AndroidWidgetUpdater : IWidgetUpdater
{
    public void Refresh()
    {
        try
        {
            var ctx = Android.App.Application.Context;
            var mgr = AppWidgetManager.GetInstance(ctx);
            var ids = mgr?.GetAppWidgetIds(new ComponentName(ctx, Java.Lang.Class.FromType(typeof(TodayWidgetProvider))));
            if (ids is null || ids.Length == 0) return;
            var intent = new Intent(ctx, typeof(TodayWidgetProvider));
            intent.SetAction(AppWidgetManager.ActionAppwidgetUpdate);
            intent.PutExtra(AppWidgetManager.ExtraAppwidgetIds, ids);
            ctx.SendBroadcast(intent);
        }
        catch (Exception) { }
    }
}

