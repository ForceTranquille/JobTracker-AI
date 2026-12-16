using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Dépôt d'offres suggérées en mémoire.
/// </summary>
public sealed class FakeOffreSuggereeRepository : IOffreSuggereeRepository
{
    /// <summary>Offres conservées en mémoire.</summary>
    public List<OffreSuggeree> Offres { get; } = [];

    /// <summary>Nombre d'appels à <see cref="ExisteAsync"/>.</summary>
    public int NombreVerificationsExistence { get; private set; }

    /// <inheritdoc />
    public Task<bool> ExisteAsync(string source, string idExterne, CancellationToken cancellationToken = default)
    {
        NombreVerificationsExistence++;
        return Task.FromResult(Offres.Any(o => o.Source == source && o.IdExterne == idExterne));
    }

    /// <inheritdoc />
    public Task<OffreSuggeree?> ObtenirParSourceAsync(
        string source,
        string idExterne,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Offres.FirstOrDefault(o => o.Source == source && o.IdExterne == idExterne));

    /// <inheritdoc />
    public Task AjouterAsync(OffreSuggeree offre, CancellationToken cancellationToken = default)
    {
        Offres.Add(offre);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<OffreSuggeree?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Offres.FirstOrDefault(o => o.Id == id));

    /// <inheritdoc />
    public Task<IReadOnlyList<OffreSuggeree>> ListerAsync(
        StatutSuggestion? statut,
        int? scoreMin,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OffreSuggeree>>(Offres
            .Where(o => statut is null || o.Statut == statut)
            .Where(o => scoreMin is null || (o.Score is not null && o.Score.Valeur >= scoreMin))
            .ToList());
}
