using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des entreprises.
/// </summary>
public interface IEntrepriseRepository
{
    /// <summary>Retourne l'entreprise portant cet identifiant, ou <c>null</c> si elle n'existe pas.</summary>
    Task<Entreprise?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Indique si une entreprise portant cet identifiant existe.</summary>
    Task<bool> ExisteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne l'entreprise portant ce nom (sans tenir compte de la casse ni des espaces superflus),
    /// ou <c>null</c> s'il n'y en a aucune. Entité suivie.
    /// </summary>
    Task<Entreprise?> TrouverParNomAsync(string nom, CancellationToken cancellationToken = default);

    /// <summary>Retourne toutes les entreprises, triées par nom.</summary>
    Task<IReadOnlyList<Entreprise>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Ajoute une nouvelle entreprise (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(Entreprise entreprise, CancellationToken cancellationToken = default);
}
