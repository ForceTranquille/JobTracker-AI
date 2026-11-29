using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Temps;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ListerRelancesDues;

/// <summary>
/// Retourne les relances dues, de la plus ancienne échéance à la plus récente.
/// </summary>
/// <remarks>
/// Le dépôt fournit un pré-filtre sur la date ; la règle finale reste
/// <see cref="Domain.Entities.Candidature.RelanceEstDue(DateOnly)"/>.
/// </remarks>
public sealed class ListerRelancesDuesQueryHandler(
    ICandidatureRepository candidatureRepository,
    TimeProvider timeProvider) : IRequestHandler<ListerRelancesDuesQuery, IReadOnlyList<CandidatureDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<CandidatureDto>> Handle(
        ListerRelancesDuesQuery request,
        CancellationToken cancellationToken)
    {
        var aujourdhui = timeProvider.Aujourdhui();
        var candidatures = await candidatureRepository.ListerAvecRelanceAsync(aujourdhui, cancellationToken);

        return candidatures
            .Where(c => c.RelanceEstDue(aujourdhui))
            .OrderBy(c => c.DateRelance)
            .Select(c => CandidatureDto.FromEntity(c, aujourdhui))
            .ToList();
    }
}
