using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.ListerOffresEmploi;

/// <summary>
/// Retourne les offres d'emploi correspondant au filtre.
/// </summary>
public sealed class ListerOffresEmploiQueryHandler(IOffreEmploiRepository offreEmploiRepository)
    : IRequestHandler<ListerOffresEmploiQuery, IReadOnlyList<OffreEmploiDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreEmploiDto>> Handle(
        ListerOffresEmploiQuery request,
        CancellationToken cancellationToken)
    {
        var offres = await offreEmploiRepository.ListerAsync(request.EntrepriseId, cancellationToken);
        return offres.Select(OffreEmploiDto.FromEntity).ToList();
    }
}
