using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ObtenirCandidature;

/// <summary>
/// Requête qui retourne une candidature par son identifiant, historique inclus.
/// </summary>
public sealed record ObtenirCandidatureQuery(Guid Id) : IRequest<CandidatureDto>;
