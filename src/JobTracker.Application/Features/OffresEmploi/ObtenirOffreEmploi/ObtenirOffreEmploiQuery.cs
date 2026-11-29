using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.ObtenirOffreEmploi;

/// <summary>
/// Requête qui retourne une offre d'emploi par son identifiant.
/// </summary>
public sealed record ObtenirOffreEmploiQuery(Guid Id) : IRequest<OffreEmploiDto>;
