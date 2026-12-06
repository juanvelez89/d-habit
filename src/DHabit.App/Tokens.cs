namespace DHabit.App;

/// <summary>Tokens del sistema de diseño D-Habit (misma fuente que Colors.xaml) para dibujar con Graphics.</summary>
public static class Tokens
{
    public static bool IsDark => Application.Current?.RequestedTheme == AppTheme.Dark;

    static Color C(string light, string dark) => Color.FromArgb(IsDark ? dark : light);

    public static Color Paper => C("#F5F2EA", "#141A16");
    public static Color PaperRaised => C("#FFFFFF", "#1C241F");
    public static Color Line => C("#E2DDD0", "#2C3630");
    public static Color LineStrong => C("#B9B3A3", "#4A5650");
    public static Color Ink => C("#18211C", "#EEF0EA");
    public static Color InkMuted => C("#5B655E", "#A3ADA5");
    public static Color Moss => C("#2E6A4D", "#6FBF92");
    public static Color MossSoft => C("#DCEADF", "#1F3328");
    public static Color OnMoss => C("#FFFFFF", "#0E1511");
    public static Color Ember => C("#D9652B", "#F08A4B");
    public static Color EmberSoft => C("#FBE3D3", "#3A2416");
    public static Color OnEmber => Color.FromArgb("#18211C");

    public static readonly string[] HabitColorKeys = { "moss", "lake", "plum", "clay", "ochre", "slate" };

    static readonly Dictionary<string, (string Light, string Dark)> Palette = new()
    {
        ["moss"] = ("#2E6A4D", "#6FBF92"),
        ["lake"] = ("#2F5F8A", "#7DB0DE"),
        ["plum"] = ("#6B3F7A", "#C49BD3"),
        ["clay"] = ("#8A4B3A", "#E09A85"),
        ["ochre"] = ("#7A6220", "#D9BE6A"),
        ["slate"] = ("#4A5560", "#A9B4BF"),
    };

    public static Color Habit(string? key)
    {
        var p = Palette.TryGetValue(key ?? "moss", out var v) ? v : Palette["moss"];
        return Color.FromArgb(IsDark ? p.Dark : p.Light);
    }

    public static Color HabitSoft(string? key) => Habit(key).WithAlpha(IsDark ? 0.28f : 0.20f);

    /// <summary>Color de texto/check legible sobre un relleno.</summary>
    public static Color On(Color fill) => fill.GetLuminosity() > 0.55f ? Color.FromArgb("#18211C") : Colors.White;
}
