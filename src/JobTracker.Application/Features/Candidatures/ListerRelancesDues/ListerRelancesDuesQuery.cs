using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ListerRelancesDues;

/// <summary>
/// Requête qui retourne les candidatures dont la relance est arrivée à échéance à la date du jour.
/// </summary>
public sealed record ListerRelancesDuesQuery : IRequest<IReadOnlyList<CandidatureDto>>;
