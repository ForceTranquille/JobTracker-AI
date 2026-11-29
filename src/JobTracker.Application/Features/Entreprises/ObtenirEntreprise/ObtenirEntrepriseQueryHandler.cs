using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Entreprises.ObtenirEntreprise;

/// <summary>
/// Retourne l'entreprise demandée.
/// </summary>
/// <exception cref="NotFoundException">Si l'entreprise n'existe pas.</exception>
public sealed class ObtenirEntrepriseQueryHandler(IEntrepriseRepository entrepriseRepository)
    : IRequestHandler<ObtenirEntrepriseQuery, EntrepriseDto>
{
    /// <inheritdoc />
    public async Task<EntrepriseDto> Handle(ObtenirEntrepriseQuery request, CancellationToken cancellationToken)
    {
        var entreprise = await entrepriseRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Entreprise), request.Id);

        return EntrepriseDto.FromEntity(entreprise);
    }
}
