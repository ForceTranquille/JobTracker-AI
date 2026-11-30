using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Dépôt d'entreprises en mémoire.
/// </summary>
public sealed class FakeEntrepriseRepository : IEntrepriseRepository
{
    /// <summary>Entreprises conservées en mémoire.</summary>
    public List<Entreprise> Entreprises { get; } = [];

    /// <inheritdoc />
    public Task<Entreprise?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entreprises.FirstOrDefault(e => e.Id == id));

    /// <inheritdoc />
    public Task<bool> ExisteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entreprises.Any(e => e.Id == id));

    /// <inheritdoc />
    public Task<Entreprise?> TrouverParNomAsync(string nom, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entreprises.FirstOrDefault(
            e => string.Equals(e.Nom, nom?.Trim(), StringComparison.OrdinalIgnoreCase)));

    /// <inheritdoc />
    public Task<IReadOnlyList<Entreprise>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Entreprise>>(Entreprises.OrderBy(e => e.Nom).ToList());

    /// <inheritdoc />
    public Task AjouterAsync(Entreprise entreprise, CancellationToken cancellationToken = default)
    {
        Entreprises.Add(entreprise);
        return Task.CompletedTask;
    }
}
