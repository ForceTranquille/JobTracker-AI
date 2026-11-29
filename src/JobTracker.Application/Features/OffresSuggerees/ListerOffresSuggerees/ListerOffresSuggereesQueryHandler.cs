using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.ListerOffresSuggerees;

/// <summary>
/// Retourne les offres suggérées triées par score décroissant (sans score en dernier), puis par date de
/// publication décroissante (à défaut, date de collecte).
/// </summary>
public sealed class ListerOffresSuggereesQueryHandler(IOffreSuggereeRepository offreSuggereeRepository)
    : IRequestHandler<ListerOffresSuggereesQuery, IReadOnlyList<OffreSuggereeDto>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreSuggereeDto>> Handle(
        ListerOffresSuggereesQuery request,
        CancellationToken cancellationToken)
    {
        var offres = await offreSuggereeRepository.ListerAsync(request.Statut, request.ScoreMin, cancellationToken);

        return Trier(offres).Select(OffreSuggereeDto.FromEntity).ToList();
    }

    /// <summary>Ordre d'affichage : score décroissant (sans score en dernier), puis date décroissante.</summary>
    public static IEnumerable<OffreSuggeree> Trier(IEnumerable<OffreSuggeree> offres) =>
        offres
            .OrderByDescending(o => o.Score?.Valeur ?? -1)
            .ThenByDescending(o => o.DatePublication ?? DateOnly.FromDateTime(o.CollecteeLeUtc))
            .ThenByDescending(o => o.CollecteeLeUtc)
            .ThenBy(o => o.Titre, StringComparer.CurrentCulture);
}
