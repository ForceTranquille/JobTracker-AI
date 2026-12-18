using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Dépôt de candidatures en mémoire.
/// </summary>
public sealed class FakeCandidatureRepository : ICandidatureRepository
{
    /// <summary>Candidatures conservées en mémoire.</summary>
    public List<Candidature> Candidatures { get; } = [];

    /// <inheritdoc />
    public Task<Candidature?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Candidatures.FirstOrDefault(c => c.Id == id));

    /// <inheritdoc />
    public Task<IReadOnlyList<Candidature>> ListerAsync(
        StatutCandidature? statut,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Candidature>>(
            Candidatures.Where(c => statut is null || c.Statut == statut).ToList());

    /// <inheritdoc />
    public Task<IReadOnlyList<Candidature>> ListerAvecRelanceAsync(
        DateOnly echeanceMax,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Candidature>>(
            Candidatures.Where(c => c.DateRelance is not null && c.DateRelance <= echeanceMax).ToList());

    /// <inheritdoc />
    public Task<IReadOnlyList<Candidature>> ListerPourMiseAJourAsync(
        Guid? offreEmploiId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Candidature>>(
            Candidatures.Where(c => offreEmploiId is null || c.OffreEmploiId == offreEmploiId).ToList());

    /// <inheritdoc />
    public Task AjouterAsync(Candidature candidature, CancellationToken cancellationToken = default)
    {
        Candidatures.Add(candidature);
        return Task.CompletedTask;
    }
}
