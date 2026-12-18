using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implémentation EF Core de <see cref="ICandidatureRepository"/>. Chaque candidature est chargée avec son
/// historique (inclusion explicite) et son score (type possédé, chargé automatiquement).
/// </summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class CandidatureRepository(JobTrackerDbContext context) : ICandidatureRepository
{
    /// <inheritdoc />
    /// <remarks>Agrégat suivi : il peut être modifié puis enregistré par l'unité de travail.</remarks>
    public Task<Candidature?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Candidatures
            .Include(c => c.Historique)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Candidature>> ListerAsync(
        StatutCandidature? statut,
        CancellationToken cancellationToken = default)
    {
        var requete = context.Candidatures
            .AsNoTracking()
            .Include(c => c.Historique)
            .AsQueryable();

        if (statut is { } valeur)
        {
            requete = requete.Where(c => c.Statut == valeur);
        }

        return await requete
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Entités suivies : l'appelant peut, par exemple, annuler ou replanifier une relance puis enregistrer.
    /// </remarks>
    public async Task<IReadOnlyList<Candidature>> ListerAvecRelanceAsync(
        DateOnly echeanceMax,
        CancellationToken cancellationToken = default) =>
        await context.Candidatures
            .Include(c => c.Historique)
            .Where(c => c.DateRelance != null && c.DateRelance <= echeanceMax)
            .OrderBy(c => c.DateRelance)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Candidature>> ListerPourMiseAJourAsync(
        Guid? offreEmploiId,
        CancellationToken cancellationToken = default) =>
        await context.Candidatures
            .Where(c => offreEmploiId == null || c.OffreEmploiId == offreEmploiId)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(Candidature candidature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidature);
        context.Candidatures.Add(candidature);
        return Task.CompletedTask;
    }
}
