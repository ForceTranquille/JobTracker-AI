using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt d'entreprises suivies en mémoire.</summary>
public sealed class FakeEntrepriseSuivieRepository : IEntrepriseSuivieRepository
{
    /// <summary>Entreprises conservées en mémoire.</summary>
    public List<EntrepriseSuivie> Entreprises { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<EntrepriseSuivie>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<EntrepriseSuivie>>(Entreprises.ToList());

    /// <inheritdoc />
    public Task<EntrepriseSuivie?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entreprises.FirstOrDefault(e => e.Id == id));

    /// <inheritdoc />
    public Task AjouterAsync(EntrepriseSuivie entreprise, CancellationToken cancellationToken = default)
    {
        Entreprises.Add(entreprise);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(EntrepriseSuivie entreprise) => Entreprises.Remove(entreprise);
}
