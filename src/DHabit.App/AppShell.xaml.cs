using DHabit.App.Features;

namespace DHabit.App;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(HabitDetailPage), typeof(HabitDetailPage));
        Routing.RegisterRoute(nameof(HabitEditorPage), typeof(HabitEditorPage));
        Routing.RegisterRoute(nameof(ArchivedPage), typeof(ArchivedPage));
        Routing.RegisterRoute(nameof(AboutPage), typeof(AboutPage));
    }
}
