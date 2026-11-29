using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.ListerOffresEmploi;

/// <summary>
/// Requête qui retourne les offres d'emploi, éventuellement filtrées par entreprise.
/// </summary>
/// <param name="EntrepriseId">Filtre facultatif ; <c>null</c> pour toutes les offres.</param>
public sealed record ListerOffresEmploiQuery(Guid? EntrepriseId = null) : IRequest<IReadOnlyList<OffreEmploiDto>>;
