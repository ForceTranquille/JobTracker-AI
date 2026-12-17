using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.SupprimerOffrePublique;

/// <summary>Supprime l'offre.</summary>
/// <exception cref="NotFoundException">Si l'offre n'existe pas.</exception>
public sealed class SupprimerOffrePubliqueCommandHandler(IOffreFonctionPubliqueRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerOffrePubliqueCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerOffrePubliqueCommand request, CancellationToken cancellationToken)
    {
        var offre = await repository.ObtenirAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Offre de la fonction publique", request.Id);
        repository.Supprimer(offre);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
