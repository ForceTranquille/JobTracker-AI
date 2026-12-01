using JobTracker.Application.Dtos;
using JobTracker.Domain.Referentiels;
using MediatR;

namespace JobTracker.Application.Features.Radar.ListerCodesCnp;

/// <summary>Requête qui retourne les codes CNP des métiers des TI proposés dans le radar.</summary>
public sealed record ListerCodesCnpQuery : IRequest<IReadOnlyList<CodeCnpDto>>;

/// <summary>Retourne le référentiel <see cref="CodesCnp"/>.</summary>
public sealed class ListerCodesCnpQueryHandler : IRequestHandler<ListerCodesCnpQuery, IReadOnlyList<CodeCnpDto>>
{
    /// <inheritdoc />
    public Task<IReadOnlyList<CodeCnpDto>> Handle(ListerCodesCnpQuery request, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CodeCnpDto>>(CodesCnp.Tous.Select(c => new CodeCnpDto(c.Code, c.Titre)).ToList());
}
