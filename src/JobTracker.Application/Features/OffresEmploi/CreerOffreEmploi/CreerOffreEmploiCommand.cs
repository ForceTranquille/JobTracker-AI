using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.CreerOffreEmploi;

/// <summary>
/// Commande de création d'une offre d'emploi, compétences demandées incluses.
/// Retourne l'identifiant de l'offre créée.
/// </summary>
/// <param name="Salaire">Fourchette salariale facultative.</param>
/// <param name="Competences">Compétences demandées ; <c>null</c> ou vide si aucune.</param>
public sealed record CreerOffreEmploiCommand(
    string Titre,
    string Description,
    Guid EntrepriseId,
    TypeEmploi TypeEmploi = TypeEmploi.TempsPlein,
    ModeTravail ModeTravail = ModeTravail.Presentiel,
    string? Url = null,
    string? Localisation = null,
    SalaireDto? Salaire = null,
    DateOnly? DatePublication = null,
    IReadOnlyList<CompetenceRequiseDto>? Competences = null) : IRequest<Guid>, IDonneesOffreEmploi;
