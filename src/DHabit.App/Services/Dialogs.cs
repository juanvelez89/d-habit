using DHabit.Core.Domain;

namespace DHabit.App.Services;

public static class Dialogs
{
    static Page? Page => Shell.Current ?? Application.Current?.Windows.FirstOrDefault()?.Page;

    public static Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Page?.DisplayAlertAsync(title, message, accept, cancel) ?? Task.FromResult(false);

    public static Task InfoAsync(string message, string? title = null) =>
        Page?.DisplayAlertAsync(title ?? "D-Habit", message, Loc.T("ok")) ?? Task.CompletedTask;

    public static Task<string?> SheetAsync(string title, string cancel, string? destruction, params string[] buttons) =>
        Page?.DisplayActionSheetAsync(title, cancel, destruction, buttons) ?? Task.FromResult<string?>(null);

    public static void Haptic()
    {
        try { HapticFeedback.Default.Perform(HapticFeedbackType.Click); } catch { }
    }
}

public static class ThemeService
{
    public static void Apply(ThemeSetting theme)
    {
        if (Application.Current is null) return;
        Application.Current.UserAppTheme = theme switch
        {
            ThemeSetting.Light => AppTheme.Light,
            ThemeSetting.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }
}
