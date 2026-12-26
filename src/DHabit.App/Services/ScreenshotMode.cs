#if DEBUG
using DHabit.App.Features;
using DHabit.App.ViewModels;
using DHabit.Core;
using DHabit.Core.Abstractions;
using DHabit.Core.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace DHabit.App.Services;

/// <summary>
/// Solo en Debug: datos de ejemplo y pantalla fija para las capturas de la App Store.
/// Se activa con DHABIT_SCREENSHOT=today|detail|stats|dark|data (en el simulador: SIMCTL_CHILD_DHABIT_SCREENSHOT)
/// y DHABIT_LANG=es|en. Ver .github/workflows/ios-screenshots.yml.
/// </summary>
public static class ScreenshotMode
{
    public static string? Scene => Environment.GetEnvironmentVariable("DHABIT_SCREENSHOT");

    static string Lang => Environment.GetEnvironmentVariable("DHABIT_LANG") is "en" ? "en" : "es";

    public static Page Prepare(IServiceProvider services, string scene)
    {
        var placeholder = new ContentPage { BackgroundColor = Color.FromArgb("#2E6A4D") };
        _ = Task.Run(async () =>
        {
            try
            {
                var lang = Lang;
                var settings = new AppSettings
                {
                    Language = lang,
                    Theme = scene == "dark" ? ThemeSetting.Dark : ThemeSetting.Light,
                    OnboardingDone = true,
                };
                var (habits, checkIns) = Seed(DateOnly.FromDateTime(DateTime.Now), lang);
                // Directo a los repositorios: sin reprogramar recordatorios (lento recién arrancado el simulador).
                await services.GetRequiredService<IHabitRepository>().ReplaceAllAsync(habits, checkIns);
                await services.GetRequiredService<ISettingsRepository>().SaveAsync(settings);
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Loc.SetLanguage(lang);
                    ThemeService.Apply(settings.Theme);
                    Application.Current!.Windows[0].Page = BuildPage(services, scene, habits[0].Id);
                });
            }
            catch (Exception ex)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                    placeholder.Content = new Label { Text = ex.ToString(), TextColor = Colors.White, Margin = 24, FontSize = 12 });
            }
        });
        return placeholder;
    }

    static Page BuildPage(IServiceProvider services, string scene, Guid firstHabit)
    {
        if (scene == "data")
        {
            var page = services.GetRequiredService<OnboardingPage>();
            ((OnboardingViewModel)page.BindingContext).Step = 2;
            return page;
        }

        var shell = new AppShell();
        var target = scene switch
        {
            "stats" => "//stats",
            "detail" => $"{nameof(HabitDetailPage)}?id={firstHabit}",
            _ => null,
        };
        if (target is not null)
        {
            shell.Loaded += async (_, _) =>
            {
                await Task.Delay(300);
                await shell.GoToAsync(target, false);
            };
        }
        return shell;
    }

    sealed record Demo(string Es, string En, string Color, TimeOnly? Reminder, int Streak, bool DoneToday, double Rate, int RestDaysAgo);

    static (List<Habit>, List<CheckIn>) Seed(DateOnly today, string lang)
    {
        var demos = new[]
        {
            new Demo("Leer 20 páginas", "Read 20 pages", "moss", new TimeOnly(21, 30), 12, true, 0.85, -1),
            new Demo("Meditar", "Meditate", "plum", new TimeOnly(7, 0), 5, true, 0.8, 2),
            new Demo("Beber 2 litros de agua", "Drink 2 liters of water", "lake", null, 3, false, 0.7, -1),
            new Demo("Estirar", "Stretch", "slate", null, 4, false, 0.65, -1),
        };

        var rnd = new Random(42);
        var now = DateTimeOffset.Now;
        var start = today.AddDays(-84);
        var habits = new List<Habit>();
        var checkIns = new List<CheckIn>();

        for (int i = 0; i < demos.Length; i++)
        {
            var d = demos[i];
            var h = new Habit
            {
                Name = lang == "en" ? d.En : d.Es,
                ColorKey = d.Color,
                StartDate = start,
                SortOrder = i,
                CreatedAt = now,
                UpdatedAt = now,
                Reminders = d.Reminder is { } t ? new() { new Reminder(Guid.NewGuid(), t, true) } : new(),
            };
            habits.Add(h);

            // Racha actual: los últimos días seguidos hechos; el día justo anterior, fallado.
            int streakDaysBeforeToday = d.DoneToday ? d.Streak - 1 : d.Streak;
            var streakStart = today.AddDays(-streakDaysBeforeToday);
            var breakDay = streakStart.AddDays(-1);

            for (var day = start; day <= today; day = day.AddDays(1))
            {
                CheckInStatus? status;
                if (day == today) status = d.DoneToday ? CheckInStatus.Done : null;
                else if (d.RestDaysAgo > 0 && day == today.AddDays(-d.RestDaysAgo)) status = CheckInStatus.Rest;
                else if (day >= streakStart) status = CheckInStatus.Done;
                else if (day == breakDay) status = null;
                else status = rnd.NextDouble() < d.Rate ? CheckInStatus.Done : null;

                if (status is { } s) checkIns.Add(new CheckIn(Guid.NewGuid(), h.Id, day, s, now));
            }
        }
        return (habits, checkIns);
    }
}
#endif
