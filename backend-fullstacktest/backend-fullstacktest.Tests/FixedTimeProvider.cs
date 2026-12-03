namespace backend_fullstacktest.Tests;

/// <summary>
/// Relógio fixo para os testes não dependerem da data real.
/// </summary>
public sealed class FixedTimeProvider(DateOnly today) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
}
