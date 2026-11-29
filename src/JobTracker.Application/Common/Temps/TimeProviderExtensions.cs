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
}
