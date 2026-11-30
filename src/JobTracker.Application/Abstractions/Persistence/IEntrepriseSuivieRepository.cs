using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des entreprises suivies.
/// </summary>
public interface IEntrepriseSuivieRepository
{
    /// <summary>Retourne toutes les entreprises suivies, triées par nom.</summary>
    Task<IReadOnlyList<EntrepriseSuivie>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Retourne l'entreprise suivie portant cet identifiant (suivie), ou <c>null</c>.</summary>
    Task<EntrepriseSuivie?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une entreprise suivie (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(EntrepriseSuivie entreprise, CancellationToken cancellationToken = default);

    /// <summary>Retire une entreprise suivie (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    void Supprimer(EntrepriseSuivie entreprise);
}
