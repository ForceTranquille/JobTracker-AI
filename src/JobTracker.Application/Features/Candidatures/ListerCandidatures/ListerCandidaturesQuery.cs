using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ListerCandidatures;

/// <summary>
/// Requête qui retourne les candidatures, éventuellement filtrées par statut.
/// </summary>
/// <param name="Statut">Filtre facultatif ; <c>null</c> pour toutes les candidatures.</param>
public sealed record ListerCandidaturesQuery(StatutCandidature? Statut = null)
    : IRequest<IReadOnlyList<CandidatureDto>>;
