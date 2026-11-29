using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implémentation EF Core de <see cref="IEntrepriseRepository"/>.
/// </summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class EntrepriseRepository(JobTrackerDbContext context) : IEntrepriseRepository
{
    /// <inheritdoc />
    public Task<Entreprise?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Entreprises.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExisteAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Entreprises.AnyAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    /// Comparaison en minuscules traduite en SQL (<c>LOWER</c>) : insensible à la casse sur SQL Server comme sur
    /// SQLite (sur SQLite, pour les lettres ASCII seulement).
    /// </remarks>
    public Task<Entreprise?> TrouverParNomAsync(string nom, CancellationToken cancellationToken = default)
    {
        var recherche = (nom ?? string.Empty).Trim().ToLowerInvariant();
        return context.Entreprises
            .OrderBy(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(e => e.Nom.ToLower() == recherche, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Entreprise>> ListerAsync(CancellationToken cancellationToken = default) =>
        await context.Entreprises
            .AsNoTracking()
            .OrderBy(e => e.Nom)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(Entreprise entreprise, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        context.Entreprises.Add(entreprise);
        return Task.CompletedTask;
    }
}
