using JobTracker.Domain.Entities;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture du profil du chercheur d'emploi.
/// </summary>
public sealed record ProfilDto(
    Guid Id,
    string NomComplet,
    string Titre,
    string ResumeCv,
    int AnneesExperience,
    IReadOnlyList<CompetenceDto> Competences,
    CoordonneesDto Coordonnees,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static ProfilDto FromEntity(Profil profil)
    {
        ArgumentNullException.ThrowIfNull(profil);
        return new ProfilDto(
            profil.Id,
            profil.NomComplet,
            profil.Titre,
            profil.ResumeCv,
            profil.AnneesExperience,
            profil.Competences.Select(CompetenceDto.FromEntity).ToList(),
            CoordonneesDto.FromEntity(profil),
            profil.CreatedAtUtc,
            profil.UpdatedAtUtc);
    }
}
