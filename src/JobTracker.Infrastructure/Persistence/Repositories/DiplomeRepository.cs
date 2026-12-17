using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IDiplomeRepository"/>.</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class DiplomeRepository(JobTrackerDbContext context) : IDiplomeRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Diplome>> ListerAsync(CancellationToken cancellationToken = default) =>
        await context.Diplomes.AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Diplome?> ObtenirAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Diplomes.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(Diplome diplome, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(diplome);
        context.Diplomes.Add(diplome);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Les pièces sont supprimées par la base (suppression en cascade), sans être chargées en mémoire.
    /// </remarks>
    public void Supprimer(Diplome diplome)
    {
        ArgumentNullException.ThrowIfNull(diplome);
        context.Diplomes.Remove(diplome);
    }

    /// <inheritdoc />
    /// <remarks>Projection : la colonne du fichier n'est jamais lue.</remarks>
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<PieceDiplomeDto>>> ListerPiecesAsync(
        IReadOnlyCollection<Guid> diplomeIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(diplomeIds);
        if (diplomeIds.Count == 0)
        {
            return new Dictionary<Guid, IReadOnlyList<PieceDiplomeDto>>();
        }

        var pieces = await context.PiecesDiplomes
            .AsNoTracking()
            .Where(p => diplomeIds.Contains(p.DiplomeId))
            .Select(p => new
            {
                p.DiplomeId,
                Dto = new PieceDiplomeDto(p.Id, p.Type, p.NomFichier, p.TypeContenu, p.TailleOctets, p.CreatedAtUtc),
            })
            .ToListAsync(cancellationToken);

        return pieces
            .GroupBy(p => p.DiplomeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PieceDiplomeDto>)g.Select(p => p.Dto).ToList());
    }

    /// <inheritdoc />
    public Task<int> CompterPiecesAsync(Guid diplomeId, CancellationToken cancellationToken = default) =>
        context.PiecesDiplomes.CountAsync(p => p.DiplomeId == diplomeId, cancellationToken);

    /// <inheritdoc />
    public Task<PieceDiplome?> ObtenirPieceAsync(
        Guid diplomeId,
        Guid pieceId,
        CancellationToken cancellationToken = default) =>
        context.PiecesDiplomes.FirstOrDefaultAsync(p => p.Id == pieceId && p.DiplomeId == diplomeId, cancellationToken);

    /// <inheritdoc />
    public Task AjouterPieceAsync(PieceDiplome piece, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(piece);
        context.PiecesDiplomes.Add(piece);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void SupprimerPiece(PieceDiplome piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        context.PiecesDiplomes.Remove(piece);
    }
}
