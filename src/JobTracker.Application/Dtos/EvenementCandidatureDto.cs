using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une entrée de l'historique d'une candidature.
/// </summary>
public sealed record EvenementCandidatureDto(
    Guid Id,
    StatutCandidature? AncienStatut,
    StatutCandidature NouveauStatut,
    string? Commentaire,
    DateTime SurvenuLeUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static EvenementCandidatureDto FromEntity(EvenementCandidature evenement)
    {
        ArgumentNullException.ThrowIfNull(evenement);
        return new EvenementCandidatureDto(
            evenement.Id,
            evenement.AncienStatut,
            evenement.NouveauStatut,
            evenement.Commentaire,
            evenement.SurvenuLeUtc);
    }
}
