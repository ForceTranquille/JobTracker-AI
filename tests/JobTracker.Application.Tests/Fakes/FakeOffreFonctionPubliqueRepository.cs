using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt d'offres de la fonction publique en mémoire.</summary>
public sealed class FakeOffreFonctionPubliqueRepository : IOffreFonctionPubliqueRepository
{
    /// <summary>Offres enregistrées.</summary>
    public List<OffreFonctionPublique> Offres { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<OffreFonctionPublique>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OffreFonctionPublique>>(Offres.ToList());

    /// <inheritdoc />
    public Task<OffreFonctionPublique?> ObtenirAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Offres.FirstOrDefault(o => o.Id == id));

    /// <inheritdoc />
    public Task<bool> ExisteAsync(string? numeroOffre, string? url, CancellationToken cancellationToken = default) =>
        Task.FromResult(Offres.Any(o =>
            (!string.IsNullOrWhiteSpace(numeroOffre) && o.NumeroOffre == numeroOffre.Trim())
            || (!string.IsNullOrWhiteSpace(url) && o.Url == url.Trim())));

    /// <inheritdoc />
    public Task AjouterAsync(OffreFonctionPublique offre, CancellationToken cancellationToken = default)
    {
        Offres.Add(offre);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(OffreFonctionPublique offre) => Offres.Remove(offre);
}
