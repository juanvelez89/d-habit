using System.Globalization;
using DHabit.Core;
using DHabit.Core.Backup;

namespace DHabit.App.Services;

public sealed class BackupService(HabitService habits, DHabit.Data.DataServices data)
{
    const int KeepAutoBackups = 5;

    public static string AppVersion => AppInfo.Current.VersionString;

    static string Platform =>
        DeviceInfo.Current.Platform == DevicePlatform.iOS ? "ios" :
        DeviceInfo.Current.Platform == DevicePlatform.Android ? "android" : "windows";

    /// <summary>Genera el archivo y lo comparte. Devuelve la ruta si no hubo hoja de compartir.</summary>
    public async Task<string?> ExportAsync()
    {
        data.Database.Checkpoint();
        var json = await habits.ExportAsync(AppVersion, Platform);
        var name = $"D-Habit-backup-{DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.dhabit";

#if WINDOWS
        var dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var path = Path.Combine(dir, name);
        await File.WriteAllTextAsync(path, json);
        return path;
#else
        var path = Path.Combine(FileSystem.CacheDirectory, name);
        await File.WriteAllTextAsync(path, json);
        await Share.Default.RequestAsync(new ShareFileRequest { Title = name, File = new ShareFile(path) });
        return null;
#endif
    }

    public async Task<(BackupDocument Doc, BackupSummary Summary)?> PickAsync()
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = Loc.T("import_backup") });
        if (file is null) return null;
        string text;
        await using (var stream = await file.OpenReadAsync())
        using (var reader = new StreamReader(stream))
            text = await reader.ReadToEndAsync();
        var doc = BackupSerializer.Parse(text);
        return (doc, BackupSerializer.Summarize(doc));
    }

    public async Task ImportAsync(BackupDocument doc)
    {
        var imported = BackupSerializer.ToDomain(doc, DateTimeOffset.Now);
        await WriteAutoBackupAsync();
        await habits.ImportAsync(imported);
        data.Database.Checkpoint();
    }

    async Task WriteAutoBackupAsync()
    {
        try
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "backups");
            Directory.CreateDirectory(dir);
            var json = await habits.ExportAsync(AppVersion, Platform);
            await File.WriteAllTextAsync(Path.Combine(dir, $"auto-{DateTime.Now:yyyyMMdd-HHmmss}.dhabit"), json);
            foreach (var old in new DirectoryInfo(dir).GetFiles("auto-*.dhabit").OrderByDescending(f => f.Name).Skip(KeepAutoBackups))
                old.Delete();
        }
        catch { }
    }
}
