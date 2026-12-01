using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Entreprise gardée sous le radar (favori), avec son contact, ses notes et la tendance de ses offres.
/// </summary>
public sealed record EntrepriseRadarDto(
    Guid Id,
    string Nom,
    string? Ville,
    string? Secteur,
    string? SiteCarrieres,
    StatutRadar Statut,
    string? ContactNom,
    string? ContactPoste,
    string? ContactCourriel,
    string? ContactLinkedIn,
    string? Notes,
    int? OffresActives,
    int? Tendance,
    DateTime? OffresVuesLeUtc,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    string? ProchaineAction,
    DateOnly? ProchaineActionLe,
    IReadOnlyList<EvenementRadarDto> Evenements)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static EntrepriseRadarDto FromEntity(EntrepriseRadar e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return new EntrepriseRadarDto(
            e.Id, e.Nom, e.Ville, e.Secteur, e.SiteCarrieres, e.Statut, e.ContactNom, e.ContactPoste,
            e.ContactCourriel, e.ContactLinkedIn, e.Notes, e.OffresActives, e.Tendance, e.OffresVuesLeUtc,
            e.CreatedAtUtc, e.UpdatedAtUtc, e.ProchaineAction, e.ProchaineActionLe,
            e.Evenements
                .OrderByDescending(ev => ev.SurvenuLeUtc)
                .ThenByDescending(ev => ev.CreatedAtUtc)
                .Select(EvenementRadarDto.FromEntity)
                .ToList());
    }
}
