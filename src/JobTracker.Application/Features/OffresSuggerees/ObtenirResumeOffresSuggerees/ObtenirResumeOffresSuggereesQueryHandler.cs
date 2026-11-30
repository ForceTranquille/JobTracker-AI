using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.ObtenirResumeOffresSuggerees;

/// <summary>
/// Calcule le résumé des offres suggérées à partir des offres au statut <see cref="StatutSuggestion.Nouvelle"/>.
/// </summary>
public sealed class ObtenirResumeOffresSuggereesQueryHandler(
    IOffreSuggereeRepository offreSuggereeRepository,
    IEnumerable<IFournisseurOffres> fournisseurs) : IRequestHandler<ObtenirResumeOffresSuggereesQuery, ResumeOffresSuggereesDto>
{
    /// <inheritdoc />
    public async Task<ResumeOffresSuggereesDto> Handle(
        ObtenirResumeOffresSuggereesQuery request,
        CancellationToken cancellationToken)
    {
        var toutes = await offreSuggereeRepository.ListerAsync(null, null, cancellationToken);
        var nouvelles = toutes.Where(o => o.Statut == StatutSuggestion.Nouvelle).ToList();

        return new ResumeOffresSuggereesDto(
            string.Join(" + ", fournisseurs.Select(f => f.Nom)),
            nouvelles.Count,
            nouvelles.Max(o => o.Score?.Valeur),
            toutes.Count == 0 ? null : (DateTime?)toutes.Max(o => o.CollecteeLeUtc));
    }
}
