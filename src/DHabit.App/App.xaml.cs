using DHabit.App.Features;
using DHabit.App.Services;
using DHabit.Core;
using DHabit.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace DHabit.App;

public partial class App : Application
{
    readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        _services = services;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window();
#if DEBUG
        if (ScreenshotMode.Scene is { Length: > 0 } scene)
        {
            window.Page = ScreenshotMode.Prepare(_services, scene);
            return window;
        }
#endif
        try
        {
            var svc = _services.GetRequiredService<HabitService>();
            var settings = svc.GetSettingsAsync().GetAwaiter().GetResult();
            Loc.SetLanguage(settings.OnboardingDone ? settings.Language : Loc.SystemLanguage());
            ThemeService.Apply(settings.Theme);
            window.Page = settings.OnboardingDone ? new AppShell() : _services.GetRequiredService<OnboardingPage>();
        }
        catch (InvalidOperationException)
        {
            Loc.SetLanguage(Loc.SystemLanguage());
            window.Page = new ContentPage { Content = new Label { Text = Loc.T("db_newer"), Margin = 24, VerticalOptions = LayoutOptions.Center } };
        }

        window.Activated += (_, _) =>
        {
            RescheduleReminders();
            _services.GetService<HabitService>()?.NotifyExternalChange();
        };
        return window;
    }

    void RescheduleReminders()
    {
        _ = Task.Run(async () =>
        {
            try { await _services.GetRequiredService<IReminderScheduler>().RescheduleAllAsync(); } catch { }
        });
    }
}

