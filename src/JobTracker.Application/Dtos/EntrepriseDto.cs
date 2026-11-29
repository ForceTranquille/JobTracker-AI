using JobTracker.Domain.Entities;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une entreprise.
/// </summary>
public sealed record EntrepriseDto(
    Guid Id,
    string Nom,
    string? Ville,
    string? Secteur,
    string? SiteWeb,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static EntrepriseDto FromEntity(Entreprise entreprise)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        return new EntrepriseDto(
            entreprise.Id,
            entreprise.Nom,
            entreprise.Ville,
            entreprise.Secteur,
            entreprise.SiteWeb,
            entreprise.CreatedAtUtc,
            entreprise.UpdatedAtUtc);
    }
}
