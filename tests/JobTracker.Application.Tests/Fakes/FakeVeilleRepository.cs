using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt de veilles en mémoire.</summary>
public sealed class FakeVeilleRepository : IVeilleRepository
{
    /// <summary>Veilles conservées en mémoire.</summary>
    public List<Veille> Veilles { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<Veille>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Veille>>(Veilles.OrderBy(v => v.Nom, StringComparer.CurrentCultureIgnoreCase).ToList());

    /// <inheritdoc />
    public Task<Veille?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Veilles.FirstOrDefault(v => v.Id == id));

    /// <inheritdoc />
    public Task AjouterAsync(Veille veille, CancellationToken cancellationToken = default)
    {
        Veilles.Add(veille);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(Veille veille) => Veilles.Remove(veille);
}
