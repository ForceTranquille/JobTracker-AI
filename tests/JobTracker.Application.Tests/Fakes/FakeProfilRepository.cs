using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Dépôt du profil en mémoire (au plus un profil).
/// </summary>
public sealed class FakeProfilRepository : IProfilRepository
{
    /// <summary>Profil conservé en mémoire, ou <c>null</c> s'il n'existe pas.</summary>
    public Profil? Profil { get; set; }

    /// <inheritdoc />
    public Task<Profil?> ObtenirAsync(CancellationToken cancellationToken = default) => Task.FromResult(Profil);

    /// <inheritdoc />
    public Task AjouterAsync(Profil profil, CancellationToken cancellationToken = default)
    {
        Profil = profil;
        return Task.CompletedTask;
    }
}
