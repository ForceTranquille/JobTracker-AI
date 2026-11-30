using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IEntrepriseSuivieRepository"/>.</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class EntrepriseSuivieRepository(JobTrackerDbContext context) : IEntrepriseSuivieRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<EntrepriseSuivie>> ListerAsync(CancellationToken cancellationToken = default)
    {
        var entreprises = await context.EntreprisesSuivies.AsNoTracking().ToListAsync(cancellationToken);
        return entreprises.OrderBy(e => e.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public Task<EntrepriseSuivie?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.EntreprisesSuivies.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(EntrepriseSuivie entreprise, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        context.EntreprisesSuivies.Add(entreprise);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(EntrepriseSuivie entreprise)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        context.EntreprisesSuivies.Remove(entreprise);
    }
}
