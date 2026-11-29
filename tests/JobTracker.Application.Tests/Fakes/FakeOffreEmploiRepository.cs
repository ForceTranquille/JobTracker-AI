using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Dépôt d'offres d'emploi en mémoire.
/// </summary>
public sealed class FakeOffreEmploiRepository : IOffreEmploiRepository
{
    /// <summary>Offres conservées en mémoire.</summary>
    public List<OffreEmploi> Offres { get; } = [];

    /// <inheritdoc />
    public Task<OffreEmploi?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Offres.FirstOrDefault(o => o.Id == id));

    /// <inheritdoc />
    public Task<bool> ExisteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Offres.Any(o => o.Id == id));

    /// <inheritdoc />
    public Task<IReadOnlyList<OffreEmploi>> ListerAsync(
        Guid? entrepriseId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OffreEmploi>>(
            Offres.Where(o => entrepriseId is null || o.EntrepriseId == entrepriseId).ToList());

    /// <inheritdoc />
    public Task AjouterAsync(OffreEmploi offre, CancellationToken cancellationToken = default)
    {
        Offres.Add(offre);
        return Task.CompletedTask;
    }
}
