using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>Dépôt des diplômes du profil et de leurs pièces jointes.</summary>
public interface IDiplomeRepository
{
    /// <summary>Retourne tous les diplômes (sans suivi des modifications).</summary>
    Task<IReadOnlyList<Diplome>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Retourne le diplôme (suivi pour modification), ou <c>null</c>.</summary>
    Task<Diplome?> ObtenirAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Ajoute un diplôme (enregistré lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(Diplome diplome, CancellationToken cancellationToken = default);

    /// <summary>Retire le diplôme ; ses pièces sont supprimées avec lui.</summary>
    void Supprimer(Diplome diplome);

    /// <summary>Retourne les pièces des diplômes donnés, sans leur contenu.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<PieceDiplomeDto>>> ListerPiecesAsync(
        IReadOnlyCollection<Guid> diplomeIds,
        CancellationToken cancellationToken = default);

    /// <summary>Nombre de pièces jointes à un diplôme.</summary>
    Task<int> CompterPiecesAsync(Guid diplomeId, CancellationToken cancellationToken = default);

    /// <summary>Retourne la pièce, contenu compris (suivie pour modification), ou <c>null</c>.</summary>
    Task<PieceDiplome?> ObtenirPieceAsync(Guid diplomeId, Guid pieceId, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une pièce (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterPieceAsync(PieceDiplome piece, CancellationToken cancellationToken = default);

    /// <summary>Retire une pièce (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    void SupprimerPiece(PieceDiplome piece);
}
