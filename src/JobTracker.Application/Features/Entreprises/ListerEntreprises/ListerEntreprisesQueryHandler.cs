using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Entreprises.ListerEntreprises;

/// <summary>
/// Retourne toutes les entreprises.
/// </summary>
public sealed class ListerEntreprisesQueryHandler(IEntrepriseRepository entrepriseRepository)
    : IRequestHandler<ListerEntreprisesQuery, IReadOnlyList<EntrepriseDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<EntrepriseDto>> Handle(
        ListerEntreprisesQuery request,
        CancellationToken cancellationToken)
    {
        var entreprises = await entrepriseRepository.ListerAsync(cancellationToken);
        return entreprises.Select(EntrepriseDto.FromEntity).ToList();
    }
}
