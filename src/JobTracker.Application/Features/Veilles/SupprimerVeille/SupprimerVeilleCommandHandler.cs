using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Veilles.SupprimerVeille;

/// <summary>Supprime une veille.</summary>
/// <exception cref="NotFoundException">Si la veille n'existe pas.</exception>
public sealed class SupprimerVeilleCommandHandler(IVeilleRepository veilleRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerVeilleCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerVeilleCommand request, CancellationToken cancellationToken)
    {
        var veille = await veilleRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Veille), request.Id);

        veilleRepository.Supprimer(veille);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
