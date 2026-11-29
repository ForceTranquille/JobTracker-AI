using JobTracker.Application.Abstractions.Persistence;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Unité de travail factice qui compte les sauvegardes.
/// </summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    /// <summary>Nombre d'appels à <see cref="SauvegarderAsync"/>.</summary>
    public int NombreSauvegardes { get; private set; }

    /// <inheritdoc />
    public Task<int> SauvegarderAsync(CancellationToken cancellationToken = default)
    {
        NombreSauvegardes++;
        return Task.FromResult(0);
    }
}
