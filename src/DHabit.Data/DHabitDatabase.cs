using SQLite;

namespace DHabit.Data;

/// <summary>Conexión única con bloqueo; todas las operaciones son transacciones cortas.</summary>
public sealed class DHabitDatabase : IDisposable
{
    public const int CurrentSchemaVersion = 1;

    readonly SQLiteConnection _conn;
    readonly object _gate = new();

    public string Path { get; }

    public DHabitDatabase(string path)
    {
        Path = path;
        _conn = new SQLiteConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
        _conn.BusyTimeout = TimeSpan.FromSeconds(2);
        _conn.ExecuteScalar<string>("PRAGMA journal_mode=WAL");
        _conn.Execute("PRAGMA foreign_keys=ON");
        Migrations.Run(_conn);
    }

    public T Run<T>(Func<SQLiteConnection, T> action)
    {
        lock (_gate) return action(_conn);
    }

    public void Run(Action<SQLiteConnection> action) => Run<object?>(c => { action(c); return null; });

    public void InTransaction(Action<SQLiteConnection> action)
    {
        lock (_gate)
        {
            _conn.BeginTransaction();
            try { action(_conn); _conn.Commit(); }
            catch { _conn.Rollback(); throw; }
        }
    }

    public void Checkpoint() => Run(c => c.ExecuteScalar<int>("PRAGMA wal_checkpoint(TRUNCATE)"));

    public void Dispose() { lock (_gate) _conn.Dispose(); }
}

internal static class Migrations
{
    static readonly string[] M001 =
    {
        @"CREATE TABLE IF NOT EXISTS Habit (
            Id TEXT PRIMARY KEY, Name TEXT NOT NULL, Description TEXT, ColorKey TEXT NOT NULL,
            IconKey TEXT, ScheduleType INTEGER NOT NULL, WeekdaysMask INTEGER NOT NULL,
            StartDate TEXT NOT NULL, SortOrder INTEGER NOT NULL, IsArchived INTEGER NOT NULL DEFAULT 0,
            CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL)",
        @"CREATE TABLE IF NOT EXISTS CheckIn (
            Id TEXT PRIMARY KEY, HabitId TEXT NOT NULL REFERENCES Habit(Id) ON DELETE CASCADE,
            Date TEXT NOT NULL, Status INTEGER NOT NULL, CreatedAt TEXT NOT NULL,
            UNIQUE (HabitId, Date))",
        @"CREATE TABLE IF NOT EXISTS Reminder (
            Id TEXT PRIMARY KEY, HabitId TEXT NOT NULL REFERENCES Habit(Id) ON DELETE CASCADE,
            Time TEXT NOT NULL, IsEnabled INTEGER NOT NULL DEFAULT 1)",
        @"CREATE TABLE IF NOT EXISTS ArchivePeriod (
            Id TEXT PRIMARY KEY, HabitId TEXT NOT NULL REFERENCES Habit(Id) ON DELETE CASCADE,
            ""From"" TEXT NOT NULL, ""To"" TEXT)",
        "CREATE TABLE IF NOT EXISTS AppSettings (Id INTEGER PRIMARY KEY CHECK (Id = 1), Json TEXT NOT NULL)",
        "CREATE TABLE IF NOT EXISTS WidgetConfig (Id INTEGER PRIMARY KEY CHECK (Id = 1), DayStartsAt TEXT NOT NULL, FirstDayOfWeek INTEGER NOT NULL)",
        "CREATE TABLE IF NOT EXISTS SchemaInfo (Version INTEGER NOT NULL)",
        "CREATE INDEX IF NOT EXISTS IX_CheckIn_Date ON CheckIn(Date)",
    };

    public static void Run(SQLiteConnection c)
    {
        c.Execute("CREATE TABLE IF NOT EXISTS SchemaInfo (Version INTEGER NOT NULL)");
        var version = c.ExecuteScalar<int?>("SELECT MAX(Version) FROM SchemaInfo") ?? 0;
        if (version > DHabitDatabase.CurrentSchemaVersion)
            throw new InvalidOperationException(
                $"La base de datos es de una versión más nueva (v{version}). Actualiza D-Habit.");

        if (version < 1)
        {
            c.BeginTransaction();
            try
            {
                foreach (var sql in M001) c.Execute(sql);
                c.Execute("DELETE FROM SchemaInfo");
                c.Execute("INSERT INTO SchemaInfo(Version) VALUES (1)");
                c.Commit();
            }
            catch { c.Rollback(); throw; }
        }
    }
}
