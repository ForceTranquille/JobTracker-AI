using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.SupprimerDiplome;

/// <summary>Supprime le diplôme ; ses pièces partent avec lui.</summary>
/// <exception cref="NotFoundException">Si le diplôme n'existe pas.</exception>
public sealed class SupprimerDiplomeCommandHandler(IDiplomeRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerDiplomeCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerDiplomeCommand request, CancellationToken cancellationToken)
    {
        var diplome = await repository.ObtenirAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Diplome), request.Id);

        repository.Supprimer(diplome);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
