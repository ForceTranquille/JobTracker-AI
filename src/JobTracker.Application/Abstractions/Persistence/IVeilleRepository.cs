using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des veilles personnalisées.
/// </summary>
public interface IVeilleRepository
{
    /// <summary>Retourne toutes les veilles, triées par nom.</summary>
    Task<IReadOnlyList<Veille>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Retourne la veille portant cet identifiant (suivie), ou <c>null</c>.</summary>
    Task<Veille?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une veille (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(Veille veille, CancellationToken cancellationToken = default);

    /// <summary>Supprime une veille (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    void Supprimer(Veille veille);
}
