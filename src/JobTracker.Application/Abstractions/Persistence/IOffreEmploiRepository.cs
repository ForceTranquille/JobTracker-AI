using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des offres d'emploi (compétences requises incluses).
/// </summary>
public interface IOffreEmploiRepository
{
    /// <summary>Retourne l'offre portant cet identifiant, avec ses compétences, ou <c>null</c> si elle n'existe pas.</summary>
    Task<OffreEmploi?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Indique si une offre portant cet identifiant existe.</summary>
    Task<bool> ExisteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne les offres, avec leurs compétences, des plus récentes aux plus anciennes.
    /// </summary>
    /// <param name="entrepriseId">Filtre facultatif sur l'entreprise ; <c>null</c> pour toutes les offres.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    Task<IReadOnlyList<OffreEmploi>> ListerAsync(Guid? entrepriseId, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une nouvelle offre (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(OffreEmploi offre, CancellationToken cancellationToken = default);
}
