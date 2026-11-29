using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implémentation EF Core de <see cref="IProfilRepository"/> (application mono-utilisateur : au plus un profil).
/// </summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class ProfilRepository(JobTrackerDbContext context) : IProfilRepository
{
    /// <inheritdoc />
    /// <remarks>Entité suivie : elle peut être modifiée puis enregistrée par l'unité de travail.</remarks>
    public Task<Profil?> ObtenirAsync(CancellationToken cancellationToken = default) =>
        context.Profils
            .OrderBy(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(Profil profil, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profil);
        context.Profils.Add(profil);
        return Task.CompletedTask;
    }
}
