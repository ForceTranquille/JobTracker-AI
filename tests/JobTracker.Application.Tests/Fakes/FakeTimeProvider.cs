namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Fournisseur de temps figé, en UTC, pour rendre les tests déterministes.
/// </summary>
public sealed class FakeTimeProvider(DateTimeOffset maintenantUtc) : TimeProvider
{
    /// <summary>Crée un fournisseur figé à midi (UTC) de la date donnée.</summary>
    public FakeTimeProvider(DateOnly date)
        : this(new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero))
    {
    }

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => maintenantUtc;
}
