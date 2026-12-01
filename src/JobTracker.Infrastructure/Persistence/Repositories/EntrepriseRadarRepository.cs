using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IEntrepriseRadarRepository"/>.</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class EntrepriseRadarRepository(JobTrackerDbContext context) : IEntrepriseRadarRepository
{
    /// <inheritdoc />
    /// <remarks>Entités suivies : la recherche du radar y enregistre le nombre d'offres observé.</remarks>
    public async Task<IReadOnlyList<EntrepriseRadar>> ListerAsync(CancellationToken cancellationToken = default)
    {
        var entreprises = await context.EntreprisesRadar.Include(e => e.Evenements).ToListAsync(cancellationToken);
        return entreprises.OrderBy(e => e.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public Task<EntrepriseRadar?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.EntreprisesRadar.Include(e => e.Evenements).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(EntrepriseRadar entreprise, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        context.EntreprisesRadar.Add(entreprise);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(EntrepriseRadar entreprise)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        context.EntreprisesRadar.Remove(entreprise);
    }
}
