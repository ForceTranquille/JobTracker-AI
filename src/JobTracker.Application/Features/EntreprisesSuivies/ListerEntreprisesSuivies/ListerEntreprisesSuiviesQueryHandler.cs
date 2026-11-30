using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.EntreprisesSuivies.ListerEntreprisesSuivies;

/// <summary>Retourne les entreprises suivies.</summary>
public sealed class ListerEntreprisesSuiviesQueryHandler(IEntrepriseSuivieRepository repository)
    : IRequestHandler<ListerEntreprisesSuiviesQuery, IReadOnlyList<EntrepriseSuivieDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<EntrepriseSuivieDto>> Handle(
        ListerEntreprisesSuiviesQuery request,
        CancellationToken cancellationToken)
    {
        var entreprises = await repository.ListerAsync(cancellationToken);
        return entreprises.Select(EntrepriseSuivieDto.FromEntity).ToList();
    }
}
