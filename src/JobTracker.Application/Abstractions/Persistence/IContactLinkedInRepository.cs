using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des relations LinkedIn importées.
/// </summary>
public interface IContactLinkedInRepository
{
    /// <summary>Retourne toutes les relations importées (sans suivi).</summary>
    Task<IReadOnlyList<ContactLinkedIn>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Nombre de relations et date du dernier import (ou <c>null</c> s'il n'y en a aucune).</summary>
    Task<(int Nombre, DateTime? ImporteLeUtc)> ResumerAsync(CancellationToken cancellationToken = default);

    /// <summary>Remplace toutes les relations par celles-ci (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task RemplacerToutesAsync(IReadOnlyList<ContactLinkedIn> contacts, CancellationToken cancellationToken = default);
}
