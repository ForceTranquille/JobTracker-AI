using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.AjouterPieceDiplome;

/// <summary>Joint le fichier au diplôme, après vérification de son format et du nombre de pièces.</summary>
/// <exception cref="NotFoundException">Si le diplôme n'existe pas.</exception>
/// <exception cref="DomainException">Si le fichier n'est pas un PDF ou une photo, ou si le diplôme a déjà trop de pièces.</exception>
public sealed class AjouterPieceDiplomeCommandHandler(IDiplomeRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<AjouterPieceDiplomeCommand, PieceDiplomeDto>
{
    /// <inheritdoc />
    public async Task<PieceDiplomeDto> Handle(AjouterPieceDiplomeCommand request, CancellationToken cancellationToken)
    {
        _ = await repository.ObtenirAsync(request.DiplomeId, cancellationToken)
            ?? throw new NotFoundException(nameof(Diplome), request.DiplomeId);

        if (await repository.CompterPiecesAsync(request.DiplomeId, cancellationToken) >= PieceDiplome.NombreMaxParDiplome)
        {
            throw new DomainException(
                $"Un diplôme peut avoir au plus {PieceDiplome.NombreMaxParDiplome} pièces : supprimez-en une d'abord.");
        }

        var piece = PieceDiplome.Creer(request.DiplomeId, request.Type, request.NomFichier, request.Contenu);
        await repository.AjouterPieceAsync(piece, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return new PieceDiplomeDto(
            piece.Id,
            piece.Type,
            piece.NomFichier,
            piece.TypeContenu,
            piece.TailleOctets,
            piece.CreatedAtUtc);
    }
}
