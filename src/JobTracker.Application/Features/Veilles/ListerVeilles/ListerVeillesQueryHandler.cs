using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Veilles.ListerVeilles;

/// <summary>Retourne toutes les veilles personnalisées.</summary>
public sealed class ListerVeillesQueryHandler(IVeilleRepository veilleRepository)
    : IRequestHandler<ListerVeillesQuery, IReadOnlyList<VeilleDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<VeilleDto>> Handle(ListerVeillesQuery request, CancellationToken cancellationToken)
    {
        var veilles = await veilleRepository.ListerAsync(cancellationToken);
        return veilles.Select(VeilleDto.FromEntity).ToList();
    }
}
