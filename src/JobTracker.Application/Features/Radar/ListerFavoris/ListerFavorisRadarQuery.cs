using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Radar.ListerFavoris;

/// <summary>Requête qui retourne les entreprises gardées sous le radar, triées par nom.</summary>
public sealed record ListerFavorisRadarQuery : IRequest<IReadOnlyList<EntrepriseRadarDto>>;

/// <summary>Retourne les favoris du radar.</summary>
public sealed class ListerFavorisRadarQueryHandler(IEntrepriseRadarRepository repository)
    : IRequestHandler<ListerFavorisRadarQuery, IReadOnlyList<EntrepriseRadarDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<EntrepriseRadarDto>> Handle(ListerFavorisRadarQuery request, CancellationToken cancellationToken) =>
        (await repository.ListerAsync(cancellationToken)).Select(EntrepriseRadarDto.FromEntity).ToList();
}
