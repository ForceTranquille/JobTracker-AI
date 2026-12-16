using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des offres suggérées (compétences et score inclus).
/// </summary>
public interface IOffreSuggereeRepository
{
    /// <summary>Indique si une offre de cette source porte déjà cet identifiant externe.</summary>
    Task<bool> ExisteAsync(string source, string idExterne, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne l'offre de cette source qui porte cet identifiant externe (suivie), ou <c>null</c> s'il n'y en a pas.
    /// </summary>
    Task<OffreSuggeree?> ObtenirParSourceAsync(
        string source,
        string idExterne,
        CancellationToken cancellationToken = default);

    /// <summary>Ajoute une nouvelle offre suggérée (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(OffreSuggeree offre, CancellationToken cancellationToken = default);

    /// <summary>Retourne l'offre suggérée portant cet identifiant (suivie), ou <c>null</c> si elle n'existe pas.</summary>
    Task<OffreSuggeree?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne les offres suggérées, sans ordre garanti (le tri relève de la couche Application).
    /// </summary>
    /// <param name="statut">Filtre facultatif sur le statut ; <c>null</c> pour toutes les offres.</param>
    /// <param name="scoreMin">Score minimal facultatif ; une offre sans score est alors exclue.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    Task<IReadOnlyList<OffreSuggeree>> ListerAsync(
        StatutSuggestion? statut,
        int? scoreMin,
        CancellationToken cancellationToken = default);
}
