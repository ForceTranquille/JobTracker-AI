using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Temps;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ListerCandidatures;

/// <summary>
/// Retourne les candidatures correspondant au filtre.
/// </summary>
public sealed class ListerCandidaturesQueryHandler(
    ICandidatureRepository candidatureRepository,
    TimeProvider timeProvider) : IRequestHandler<ListerCandidaturesQuery, IReadOnlyList<CandidatureDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<CandidatureDto>> Handle(
        ListerCandidaturesQuery request,
        CancellationToken cancellationToken)
    {
        var aujourdhui = timeProvider.Aujourdhui();
        var candidatures = await candidatureRepository.ListerAsync(request.Statut, cancellationToken);

        return candidatures.Select(c => CandidatureDto.FromEntity(c, aujourdhui)).ToList();
    }
}
