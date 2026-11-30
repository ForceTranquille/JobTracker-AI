using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.IgnorerOffreSuggeree;

/// <summary>
/// Écarte une offre suggérée (sans effet si elle est déjà ignorée).
/// </summary>
/// <exception cref="NotFoundException">Si l'offre suggérée n'existe pas.</exception>
/// <exception cref="DomainException">Si l'offre a déjà été ajoutée aux candidatures.</exception>
public sealed class IgnorerOffreSuggereeCommandHandler(
    IOffreSuggereeRepository offreSuggereeRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<IgnorerOffreSuggereeCommand>
{
    /// <inheritdoc />
    public async Task Handle(IgnorerOffreSuggereeCommand request, CancellationToken cancellationToken)
    {
        var offre = await offreSuggereeRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreSuggeree), request.Id);

        offre.Ignorer();

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
