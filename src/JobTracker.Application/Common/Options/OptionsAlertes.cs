namespace JobTracker.Application.Common.Options;

/// <summary>
/// Options des alertes envoyées quand la collecte trouve des offres au score élevé, lues dans la section
/// <c>Alertes</c> (liaison faite par l'Infrastructure). Les canaux (courriel, ntfy) ont leurs propres sections.
/// </summary>
public sealed class OptionsAlertes
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Alertes";

    /// <summary>Seuil par défaut : une offre à 80 % ou plus déclenche une alerte.</summary>
    public const int SeuilParDefaut = 80;

    /// <summary>Si faux, aucune alerte n'est envoyée, même si des canaux sont configurés.</summary>
    public bool Active { get; set; } = true;

    /// <summary>Score minimal (0 à 100) d'une nouvelle offre pour qu'elle soit signalée.</summary>
    public int SeuilScore { get; set; } = SeuilParDefaut;

    /// <summary>Nombre maximal d'offres détaillées dans une alerte (les meilleures).</summary>
    public int MaxOffresParAlerte { get; set; } = 10;
}
