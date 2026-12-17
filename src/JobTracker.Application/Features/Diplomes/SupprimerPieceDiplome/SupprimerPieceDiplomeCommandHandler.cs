using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.SupprimerPieceDiplome;

/// <summary>Retire la pièce du diplôme.</summary>
/// <exception cref="NotFoundException">Si la pièce n'existe pas pour ce diplôme.</exception>
public sealed class SupprimerPieceDiplomeCommandHandler(IDiplomeRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerPieceDiplomeCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerPieceDiplomeCommand request, CancellationToken cancellationToken)
    {
        var piece = await repository.ObtenirPieceAsync(request.DiplomeId, request.PieceId, cancellationToken)
            ?? throw new NotFoundException(nameof(PieceDiplome), request.PieceId);

        repository.SupprimerPiece(piece);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
