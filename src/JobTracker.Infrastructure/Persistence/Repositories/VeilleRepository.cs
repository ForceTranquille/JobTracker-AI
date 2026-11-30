using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IVeilleRepository"/>.</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class VeilleRepository(JobTrackerDbContext context) : IVeilleRepository
{
    /// <inheritdoc />
    /// <remarks>Tri en mémoire, sans tenir compte de la casse (quelques veilles seulement).</remarks>
    public async Task<IReadOnlyList<Veille>> ListerAsync(CancellationToken cancellationToken = default)
    {
        var veilles = await context.Veilles.AsNoTracking().ToListAsync(cancellationToken);
        return veilles.OrderBy(v => v.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public Task<Veille?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Veilles.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(Veille veille, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(veille);
        context.Veilles.Add(veille);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(Veille veille)
    {
        ArgumentNullException.ThrowIfNull(veille);
        context.Veilles.Remove(veille);
    }
}
