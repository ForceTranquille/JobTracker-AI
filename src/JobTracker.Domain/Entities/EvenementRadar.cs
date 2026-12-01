using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Étape de la démarche auprès d'une entreprise sous le radar : changement de statut (ajouté automatiquement) ou
/// étape notée par l'utilisateur (« CV envoyé », « Entretien », avec un détail facultatif).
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

    /// <summary>Nature de l'étape.</summary>
    public EtapeRadar Etape { get; private set; }

    /// <summary>Détail de l'étape (« Avec Julie Roy, 30 minutes ») ; obligatoire pour une note libre.</summary>
    public string? Description { get; private set; }

    /// <summary>Vrai pour un événement ajouté par l'application (changement de statut).</summary>
    public bool Automatique { get; private set; }

    /// <summary>Date de l'événement (UTC).</summary>
    public DateTime SurvenuLeUtc { get; private set; }

    internal static EvenementRadar Creer(Guid entrepriseRadarId, EtapeRadar etape, string? description, bool automatique, DateTime survenuLeUtc)
    {
        if (!Enum.IsDefined(etape))
        {
            throw new DomainException("Étape inconnue.");
        }

        return new EvenementRadar
        {
            EntrepriseRadarId = entrepriseRadarId,
            Etape = etape,
            Description = etape == EtapeRadar.Note
                ? Guard.AgainstNullOrWhiteSpace(description, nameof(Description), LongueurMaxDescription)
                : Guard.Optionnel(description, nameof(Description), LongueurMaxDescription),
            Automatique = automatique,
            SurvenuLeUtc = survenuLeUtc,
        };
    }
}
