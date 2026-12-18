using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.ModifierOffreEmploi;

/// <summary>
/// Commande de modification d'une offre d'emploi. Les champs remplacent ceux de l'offre ; un salaire <c>null</c>
/// l'efface. Retourne l'offre à jour.
/// </summary>
/// <param name="Id">Offre à modifier (tirée de l'adresse de la requête).</param>
/// <param name="Competences">
/// Compétences demandées : elles remplacent entièrement les compétences existantes ; <c>null</c> les laisse
/// inchangées (par exemple celles trouvées par l'analyse IA).
/// </param>
public sealed record ModifierOffreEmploiCommand(
    Guid Id,
    string Titre,
    string Description,
    Guid EntrepriseId,
    TypeEmploi TypeEmploi = TypeEmploi.TempsPlein,
    ModeTravail ModeTravail = ModeTravail.Presentiel,
    string? Url = null,
    string? Localisation = null,
    SalaireDto? Salaire = null,
    DateOnly? DatePublication = null,
    IReadOnlyList<CompetenceRequiseDto>? Competences = null) : IRequest<OffreEmploiDto>, IDonneesOffreEmploi;
