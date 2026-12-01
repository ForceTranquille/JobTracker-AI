using JobTracker.Domain.Common;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Étape de la démarche auprès d'une entreprise sous le radar : changement de statut (ajouté automatiquement) ou
/// démarche notée à la main (« Appel avec la recruteuse »).
/// </summary>
public sealed class EvenementRadar : BaseEntity
{
    /// <summary>Longueur maximale de la description.</summary>
    public const int LongueurMaxDescription = 1_000;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private EvenementRadar()
    {
    }

    /// <summary>Entreprise sous le radar concernée.</summary>
    public Guid EntrepriseRadarId { get; private set; }

    /// <summary>Ce qui s'est passé.</summary>
    public string Description { get; private set; } = null!;

    /// <summary>Vrai pour un événement ajouté par l'application (changement de statut).</summary>
    public bool Automatique { get; private set; }

    /// <summary>Date de l'événement (UTC).</summary>
    public DateTime SurvenuLeUtc { get; private set; }

    internal static EvenementRadar Creer(Guid entrepriseRadarId, string description, bool automatique, DateTime survenuLeUtc) =>
        new()
        {
            EntrepriseRadarId = entrepriseRadarId,
            Description = Guard.AgainstNullOrWhiteSpace(description, nameof(Description), LongueurMaxDescription),
            Automatique = automatique,
            SurvenuLeUtc = survenuLeUtc,
        };
}
