using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.RestaurerOffreSuggeree;

/// <summary>
/// Remet une offre suggérée ignorée parmi les nouvelles (sans effet si elle est déjà nouvelle).
/// </summary>
/// <exception cref="NotFoundException">Si l'offre suggérée n'existe pas.</exception>
/// <exception cref="DomainException">Si l'offre a déjà été ajoutée aux candidatures.</exception>
public sealed class RestaurerOffreSuggereeCommandHandler(
    IOffreSuggereeRepository offreSuggereeRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<RestaurerOffreSuggereeCommand>
{
    /// <inheritdoc />
    public async Task Handle(RestaurerOffreSuggereeCommand request, CancellationToken cancellationToken)
    {
        var offre = await offreSuggereeRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreSuggeree), request.Id);

        offre.Restaurer();

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
