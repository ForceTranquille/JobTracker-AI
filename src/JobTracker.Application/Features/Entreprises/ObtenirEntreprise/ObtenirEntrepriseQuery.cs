using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Entreprises.ObtenirEntreprise;

/// <summary>
/// Requête qui retourne une entreprise par son identifiant.
/// </summary>
public sealed record ObtenirEntrepriseQuery(Guid Id) : IRequest<EntrepriseDto>;
