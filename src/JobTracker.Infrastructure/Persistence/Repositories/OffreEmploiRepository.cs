using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implémentation EF Core de <see cref="IOffreEmploiRepository"/>. Le salaire et les compétences
/// sont des types possédés : EF les charge automatiquement avec l'offre.
/// </summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class OffreEmploiRepository(JobTrackerDbContext context) : IOffreEmploiRepository
{
    /// <inheritdoc />
    public Task<OffreEmploi?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.OffresEmploi.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExisteAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.OffresEmploi.AnyAsync(o => o.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreEmploi>> ListerAsync(
        Guid? entrepriseId,
        CancellationToken cancellationToken = default)
    {
        var requete = context.OffresEmploi.AsNoTracking();

        if (entrepriseId is { } id)
        {
            requete = requete.Where(o => o.EntrepriseId == id);
        }

        return await requete
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task AjouterAsync(OffreEmploi offre, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offre);
        context.OffresEmploi.Add(offre);
        return Task.CompletedTask;
    }
}
