using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Radar.SupprimerFavori;

/// <summary>Commande qui retire une entreprise du radar.</summary>
public sealed record SupprimerFavoriRadarCommand(Guid Id) : IRequest;

/// <summary>Retire une entreprise du radar.</summary>
/// <exception cref="NotFoundException">Si le favori n'existe pas.</exception>
public sealed class SupprimerFavoriRadarCommandHandler(IEntrepriseRadarRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerFavoriRadarCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerFavoriRadarCommand request, CancellationToken cancellationToken)
    {
        var favori = await repository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.Id);
        repository.Supprimer(favori);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
