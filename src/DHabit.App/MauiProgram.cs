using DHabit.App.Features;
using DHabit.App.Services;
using DHabit.App.ViewModels;
using DHabit.Core;
using DHabit.Core.Abstractions;
using DHabit.Core.Time;
using DHabit.Data;
using Microsoft.Extensions.Logging;
#if ANDROID || IOS
using Plugin.LocalNotification;
#endif

namespace DHabit.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
#if ANDROID || IOS
			.UseLocalNotification()
#endif
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("BricolageGrotesque-Bold.ttf", "BricolageBold");
				fonts.AddFont("BricolageGrotesque-ExtraBold.ttf", "BricolageExtraBold");
				fonts.AddFont("IBMPlexSans-Regular.ttf", "PlexSans");
				fonts.AddFont("IBMPlexSans-SemiBold.ttf", "PlexSansSemiBold");
				fonts.AddFont("IBMPlexMono-SemiBold.ttf", "PlexMono");
			});

		var s = builder.Services;
		s.AddSingleton(_ => DHabitDataFactory.Create(Path.Combine(FileSystem.AppDataDirectory, "dhabit.db3")));
		s.AddSingleton(sp => sp.GetRequiredService<DataServices>().Habits);
		s.AddSingleton(sp => sp.GetRequiredService<DataServices>().CheckIns);
		s.AddSingleton(sp => sp.GetRequiredService<DataServices>().Settings);
		s.AddSingleton<IClock, SystemClock>();
		s.AddSingleton<ReminderScheduler>();
		s.AddSingleton<IReminderScheduler>(sp => sp.GetRequiredService<ReminderScheduler>());
		#if ANDROID
		s.AddSingleton<IWidgetUpdater, DHabit.App.Widgets.AndroidWidgetUpdater>();
#else
		s.AddSingleton<IWidgetUpdater, NoOpWidgetUpdater>();
#endif
		s.AddSingleton(sp => new HabitService(
			sp.GetRequiredService<IHabitRepository>(), sp.GetRequiredService<ICheckInRepository>(),
			sp.GetRequiredService<ISettingsRepository>(), sp.GetRequiredService<IClock>(),
			sp.GetRequiredService<IReminderScheduler>(), sp.GetRequiredService<IWidgetUpdater>()));
		s.AddSingleton<BackupService>();

		s.AddSingleton<TodayViewModel>();
		s.AddSingleton<StatsViewModel>();
		s.AddSingleton<SettingsViewModel>();
		s.AddTransient<HabitDetailViewModel>();
		s.AddTransient<HabitEditorViewModel>();
		s.AddTransient<ArchivedViewModel>();
		s.AddTransient<OnboardingViewModel>();

		s.AddTransient<TodayPage>();
		s.AddTransient<StatsPage>();
		s.AddTransient<SettingsPage>();
		s.AddTransient<HabitDetailPage>();
		s.AddTransient<HabitEditorPage>();
		s.AddTransient<ArchivedPage>();
		s.AddTransient<AboutPage>();
		s.AddTransient<OnboardingPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}

