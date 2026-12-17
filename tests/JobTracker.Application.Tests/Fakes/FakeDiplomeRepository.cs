using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt de diplômes en mémoire.</summary>
public sealed class FakeDiplomeRepository : IDiplomeRepository
{
    /// <summary>Diplômes enregistrés.</summary>
    public List<Diplome> Diplomes { get; } = [];

    /// <summary>Pièces enregistrées.</summary>
    public List<PieceDiplome> Pieces { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<Diplome>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Diplome>>(Diplomes.ToList());

    /// <inheritdoc />
    public Task<Diplome?> ObtenirAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Diplomes.FirstOrDefault(d => d.Id == id));

    /// <inheritdoc />
    public Task AjouterAsync(Diplome diplome, CancellationToken cancellationToken = default)
    {
        Diplomes.Add(diplome);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(Diplome diplome)
    {
        Diplomes.Remove(diplome);
        Pieces.RemoveAll(p => p.DiplomeId == diplome.Id);
    }

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<PieceDiplomeDto>>> ListerPiecesAsync(
        IReadOnlyCollection<Guid> diplomeIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<PieceDiplomeDto>>>(Pieces
            .Where(p => diplomeIds.Contains(p.DiplomeId))
            .GroupBy(p => p.DiplomeId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<PieceDiplomeDto>)g
                    .Select(p => new PieceDiplomeDto(p.Id, p.Type, p.NomFichier, p.TypeContenu, p.TailleOctets, p.CreatedAtUtc))
                    .ToList()));

    /// <inheritdoc />
    public Task<int> CompterPiecesAsync(Guid diplomeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Pieces.Count(p => p.DiplomeId == diplomeId));

    /// <inheritdoc />
    public Task<PieceDiplome?> ObtenirPieceAsync(Guid diplomeId, Guid pieceId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Pieces.FirstOrDefault(p => p.Id == pieceId && p.DiplomeId == diplomeId));

    /// <inheritdoc />
    public Task AjouterPieceAsync(PieceDiplome piece, CancellationToken cancellationToken = default)
    {
        Pieces.Add(piece);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void SupprimerPiece(PieceDiplome piece) => Pieces.Remove(piece);
}
