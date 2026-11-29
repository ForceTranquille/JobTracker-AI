using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.ObtenirOffreEmploi;

/// <summary>
/// Retourne l'offre d'emploi demandée.
/// </summary>
/// <exception cref="NotFoundException">Si l'offre n'existe pas.</exception>
public sealed class ObtenirOffreEmploiQueryHandler(IOffreEmploiRepository offreEmploiRepository)
    : IRequestHandler<ObtenirOffreEmploiQuery, OffreEmploiDto>
{
    /// <inheritdoc />
    public async Task<OffreEmploiDto> Handle(ObtenirOffreEmploiQuery request, CancellationToken cancellationToken)
    {
        var offre = await offreEmploiRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreEmploi), request.Id);

        return OffreEmploiDto.FromEntity(offre);
    }
}
