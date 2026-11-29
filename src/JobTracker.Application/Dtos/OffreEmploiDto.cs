using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une offre d'emploi et de ses compétences demandées.
/// </summary>
public sealed record OffreEmploiDto(
    Guid Id,
    string Titre,
    string Description,
    string? Url,
    Guid EntrepriseId,
    string? Localisation,
    TypeEmploi TypeEmploi,
    ModeTravail ModeTravail,
    SalaireDto? Salaire,
    DateOnly? DatePublication,
    IReadOnlyList<CompetenceRequiseDto> Competences,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static OffreEmploiDto FromEntity(OffreEmploi offre)
    {
        ArgumentNullException.ThrowIfNull(offre);
        return new OffreEmploiDto(
            offre.Id,
            offre.Titre,
            offre.Description,
            offre.Url,
            offre.EntrepriseId,
            offre.Localisation,
            offre.TypeEmploi,
            offre.ModeTravail,
            offre.Salaire is null ? null : SalaireDto.FromEntity(offre.Salaire),
            offre.DatePublication,
            offre.Competences.Select(CompetenceRequiseDto.FromEntity).ToList(),
            offre.CreatedAtUtc,
            offre.UpdatedAtUtc);
    }
}
