namespace DHabit.Core.Time;

public interface IClock
{
    DateTime Now { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

public static class LogicalDay
{
    /// <summary>RN-01: hoy = (ahora_local - DayStartsAt).Date</summary>
    public static DateOnly Today(DateTime now, TimeOnly dayStartsAt) =>
        DateOnly.FromDateTime(now.AddTicks(-dayStartsAt.Ticks));
}
