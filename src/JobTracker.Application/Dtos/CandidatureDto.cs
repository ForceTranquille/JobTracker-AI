using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une candidature, avec les indicateurs calculés à la date du jour.
/// </summary>
/// <param name="EstTerminee">Vrai si la candidature est dans un statut final.</param>
/// <param name="RelanceEstDue">Vrai si la relance planifiée est arrivée à échéance à la date du jour.</param>
public sealed record CandidatureDto(
    Guid Id,
    Guid OffreEmploiId,
    StatutCandidature Statut,
    DateOnly? DateCandidature,
    ScoreCorrespondanceDto? Score,
    string? Notes,
    string? LettreMotivation,
    DateOnly? DateRelance,
    bool EstTerminee,
    bool RelanceEstDue,
    IReadOnlyList<EvenementCandidatureDto> Historique,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    string? CvAdapte = null)
{
    /// <summary>
    /// Construit le DTO à partir de l'agrégat.
    /// </summary>
    /// <param name="candidature">Candidature à représenter.</param>
    /// <param name="aujourdhui">Date du jour, utilisée pour calculer <see cref="RelanceEstDue"/>.</param>
    public static CandidatureDto FromEntity(Candidature candidature, DateOnly aujourdhui)
    {
        ArgumentNullException.ThrowIfNull(candidature);
        return new CandidatureDto(
            candidature.Id,
            candidature.OffreEmploiId,
            candidature.Statut,
            candidature.DateCandidature,
            candidature.Score is null ? null : ScoreCorrespondanceDto.FromEntity(candidature.Score),
            candidature.Notes,
            candidature.LettreMotivation,
            candidature.DateRelance,
            candidature.EstTerminee,
            candidature.RelanceEstDue(aujourdhui),
            candidature.Historique
                .OrderBy(e => e.SurvenuLeUtc)
                .Select(EvenementCandidatureDto.FromEntity)
                .ToList(),
            candidature.CreatedAtUtc,
            candidature.UpdatedAtUtc,
            candidature.CvAdapte);
    }
}
