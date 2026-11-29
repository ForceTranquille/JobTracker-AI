using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.ObtenirResumeOffresSuggerees;

/// <summary>
/// Requête qui retourne le résumé des offres suggérées : source configurée, nombre de nouvelles offres,
/// meilleur score et date de la dernière collecte.
/// </summary>
public sealed record ObtenirResumeOffresSuggereesQuery : IRequest<ResumeOffresSuggereesDto>;
