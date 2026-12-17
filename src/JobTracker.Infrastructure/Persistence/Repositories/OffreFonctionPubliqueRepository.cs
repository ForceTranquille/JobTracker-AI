using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IOffreFonctionPubliqueRepository"/>.</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class OffreFonctionPubliqueRepository(JobTrackerDbContext context) : IOffreFonctionPubliqueRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreFonctionPublique>> ListerAsync(CancellationToken cancellationToken = default) =>
        await context.OffresFonctionPublique.AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<OffreFonctionPublique?> ObtenirAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.OffresFonctionPublique.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExisteAsync(string? numeroOffre, string? url, CancellationToken cancellationToken = default)
    {
        var numero = string.IsNullOrWhiteSpace(numeroOffre) ? null : numeroOffre.Trim();
        var adresse = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        if (numero is null && adresse is null)
        {
            return Task.FromResult(false);
        }

        return context.OffresFonctionPublique.AnyAsync(
            o => (numero != null && o.NumeroOffre == numero) || (adresse != null && o.Url == adresse),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task AjouterAsync(OffreFonctionPublique offre, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offre);
        context.OffresFonctionPublique.Add(offre);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(OffreFonctionPublique offre)
    {
        ArgumentNullException.ThrowIfNull(offre);
        context.OffresFonctionPublique.Remove(offre);
    }
}
