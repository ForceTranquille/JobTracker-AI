using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt des favoris du radar en mémoire.</summary>
public sealed class FakeEntrepriseRadarRepository : IEntrepriseRadarRepository
{
    /// <summary>Favoris conservés en mémoire.</summary>
    public List<EntrepriseRadar> Entreprises { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<EntrepriseRadar>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<EntrepriseRadar>>(Entreprises.OrderBy(e => e.Nom).ToList());

    /// <inheritdoc />
    public Task<EntrepriseRadar?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entreprises.FirstOrDefault(e => e.Id == id));

    /// <inheritdoc />
    public Task AjouterAsync(EntrepriseRadar entreprise, CancellationToken cancellationToken = default)
    {
        Entreprises.Add(entreprise);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(EntrepriseRadar entreprise) => Entreprises.Remove(entreprise);
}
