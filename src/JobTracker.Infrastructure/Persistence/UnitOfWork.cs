using JobTracker.Application.Abstractions.Persistence;

namespace JobTracker.Infrastructure.Persistence;

/// <summary>
/// Unité de travail EF Core : enregistre en une seule transaction les modifications suivies par le contexte.
/// </summary>
/// <param name="context">Contexte partagé (portée de la requête) avec les dépôts.</param>
public sealed class UnitOfWork(JobTrackerDbContext context) : IUnitOfWork
{
    /// <inheritdoc />
    public Task<int> SauvegarderAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
