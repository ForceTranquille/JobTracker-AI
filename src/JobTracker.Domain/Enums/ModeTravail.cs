namespace JobTracker.Domain.Enums;

/// <summary>
/// Lieu d'exécution du travail.
/// </summary>
public enum ModeTravail
{
    /// <summary>Travail sur place.</summary>
    Presentiel,

    /// <summary>Combinaison de présentiel et de télétravail.</summary>
    Hybride,

    /// <summary>Travail entièrement à distance.</summary>
    Teletravail,
}
