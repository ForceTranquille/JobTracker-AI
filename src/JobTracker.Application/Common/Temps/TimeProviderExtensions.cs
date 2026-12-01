namespace JobTracker.Application.Common.Temps;

/// <summary>
/// Extensions de <see cref="TimeProvider"/> utilisées par les cas d'utilisation.
/// </summary>
public static class TimeProviderExtensions
{
    /// <summary>
    /// Retourne la date du jour dans le fuseau horaire local du fournisseur de temps.
    /// </summary>
    /// <remarks>
    /// Le domaine reçoit cette date en paramètre (<c>aujourdhui</c>) ; en test, un faux
    /// <see cref="TimeProvider"/> permet de la fixer.
    /// </remarks>
    public static DateOnly Aujourdhui(this TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
    }

    /// <summary>
    /// Date locale (fuseau du fournisseur de temps) d'un instant enregistré en UTC : une offre collectée à 20 h à
    /// Montréal est du jour même, pas du lendemain comme sa date UTC.
    /// </summary>
    public static DateOnly DateLocale(this TimeProvider timeProvider, DateTime instantUtc)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        var utc = DateTime.SpecifyKind(instantUtc, DateTimeKind.Utc);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, timeProvider.LocalTimeZone));
    }
}
