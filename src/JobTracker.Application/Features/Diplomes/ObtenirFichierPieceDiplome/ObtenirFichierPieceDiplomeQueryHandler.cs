using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.ObtenirFichierPieceDiplome;

/// <summary>Retourne le fichier d'une pièce pour le téléchargement.</summary>
public sealed class ObtenirFichierPieceDiplomeQueryHandler(IDiplomeRepository repository)
    : IRequestHandler<ObtenirFichierPieceDiplomeQuery, FichierPieceDiplomeDto?>
{
    /// <inheritdoc />
    public async Task<FichierPieceDiplomeDto?> Handle(
        ObtenirFichierPieceDiplomeQuery request,
        CancellationToken cancellationToken)
    {
        var piece = await repository.ObtenirPieceAsync(request.DiplomeId, request.PieceId, cancellationToken);
        return piece is null ? null : new FichierPieceDiplomeDto(piece.NomFichier, piece.TypeContenu, piece.Contenu);
    }
}
