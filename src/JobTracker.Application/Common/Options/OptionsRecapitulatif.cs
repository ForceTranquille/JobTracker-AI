namespace JobTracker.Application.Common.Options;

/// <summary>
/// Options du récapitulatif quotidien (section <c>Recapitulatif</c>) : ce qui attend une action de votre part,
/// envoyé chaque matin après la collecte des offres par les canaux des alertes (courriel, ntfy).
/// </summary>
public sealed class OptionsRecapitulatif
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Recapitulatif";

    /// <summary>
    /// Si faux, le récapitulatif n'est pas envoyé après la collecte (il reste consultable dans l'application).
    /// L'envoi automatique suit l'heure de la collecte quotidienne (« Offres:Collecte ») : sans collecte planifiée,
    /// il n'y a pas d'envoi automatique ; il est aussi coupé par « Alertes:Active » à false.
    /// </summary>
    public bool Active { get; set; } = true;

    /// <summary>Score minimal (0 à 100) d'une offre suggérée pour figurer parmi les offres à ne pas laisser passer.</summary>
    public int ScoreMin { get; set; } = 70;

    /// <summary>Âge maximal (jours) d'une offre suggérée : au-delà, elle est probablement pourvue.</summary>
    public int JoursMax { get; set; } = 21;

    /// <summary>Nombre maximal d'offres suggérées détaillées.</summary>
    public int MaxOffres { get; set; } = 10;

    /// <summary>Envoyer même quand il n'y a rien à faire (sinon, aucun message ce jour-là).</summary>
    public bool EnvoyerSiVide { get; set; }
}
