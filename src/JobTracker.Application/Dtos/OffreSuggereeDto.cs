using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une offre suggérée, avec son score et ses compétences.
/// </summary>
/// <param name="Source">Source de l'offre (« Adzuna », « Exemple »…), à citer à l'affichage.</param>
/// <param name="CandidatureId">Candidature créée, si l'offre a été ajoutée.</param>
public sealed record OffreSuggereeDto(
    Guid Id,
    string Source,
    string IdExterne,
    string Titre,
    string NomEntreprise,
    string? Lieu,
    string Url,
    string Extrait,
    DateOnly? DatePublication,
    SalaireDto? Salaire,
    ScoreCorrespondanceDto? Score,
    IReadOnlyList<CompetenceRequiseDto> Competences,
    StatutSuggestion Statut,
    Guid? CandidatureId,
    DateTime CollecteeLeUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static OffreSuggereeDto FromEntity(OffreSuggeree offre)
    {
        ArgumentNullException.ThrowIfNull(offre);
        return new OffreSuggereeDto(
            offre.Id,
            offre.Source,
            offre.IdExterne,
            offre.Titre,
            offre.NomEntreprise,
            offre.Lieu,
            offre.Url,
            offre.Extrait,
            offre.DatePublication,
            offre.Salaire is null ? null : SalaireDto.FromEntity(offre.Salaire),
            offre.Score is null ? null : ScoreCorrespondanceDto.FromEntity(offre.Score),
            offre.Competences.Select(CompetenceRequiseDto.FromEntity).ToList(),
            offre.Statut,
            offre.CandidatureId,
            offre.CollecteeLeUtc);
    }
}
