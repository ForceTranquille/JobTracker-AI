using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implémentation EF Core de <see cref="IOffreSuggereeRepository"/>. Le salaire, le score et les compétences
/// sont des types possédés : EF les charge automatiquement avec l'offre.
/// </summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class OffreSuggereeRepository(JobTrackerDbContext context) : IOffreSuggereeRepository
{
    /// <inheritdoc />
    public Task<bool> ExisteAsync(string source, string idExterne, CancellationToken cancellationToken = default) =>
        context.OffresSuggerees.AnyAsync(o => o.Source == source && o.IdExterne == idExterne, cancellationToken);

    /// <inheritdoc />
    public Task<OffreSuggeree?> ObtenirParSourceAsync(
        string source,
        string idExterne,
        CancellationToken cancellationToken = default) =>
        context.OffresSuggerees.FirstOrDefaultAsync(
            o => o.Source == source && o.IdExterne == idExterne,
            cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(OffreSuggeree offre, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offre);
        context.OffresSuggerees.Add(offre);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>Agrégat suivi : il peut être modifié puis enregistré par l'unité de travail.</remarks>
    public Task<OffreSuggeree?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.OffresSuggerees.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    /// Le statut est filtré par la base ; le score minimal est appliqué en mémoire (volume modeste : quelques
    /// centaines d'offres), ce qui évite de dépendre de la traduction d'un type possédé facultatif.
    /// </remarks>
    public async Task<IReadOnlyList<OffreSuggeree>> ListerAsync(
        StatutSuggestion? statut,
        int? scoreMin,
        CancellationToken cancellationToken = default)
    {
        var requete = context.OffresSuggerees.AsNoTracking();

        if (statut is { } valeur)
        {
            requete = requete.Where(o => o.Statut == valeur);
        }

        var offres = await requete.ToListAsync(cancellationToken);

        return scoreMin is { } minimum
            ? offres.Where(o => o.Score is not null && o.Score.Valeur >= minimum).ToList()
            : offres;
    }
}
