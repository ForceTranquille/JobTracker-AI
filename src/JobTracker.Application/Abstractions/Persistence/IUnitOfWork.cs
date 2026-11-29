namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Unité de travail : enregistre en une seule transaction toutes les modifications suivies par les dépôts.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Enregistre les modifications en attente.
    /// </summary>
    /// <returns>Le nombre d'enregistrements modifiés.</returns>
    Task<int> SauvegarderAsync(CancellationToken cancellationToken = default);
}
