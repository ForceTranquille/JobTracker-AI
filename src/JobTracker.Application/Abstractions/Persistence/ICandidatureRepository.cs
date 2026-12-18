using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des candidatures. Chaque candidature est chargée avec son historique et son score (agrégat complet).
/// </summary>
public interface ICandidatureRepository
{
    /// <summary>Retourne la candidature portant cet identifiant, ou <c>null</c> si elle n'existe pas.</summary>
    Task<Candidature?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne les candidatures, des plus récentes aux plus anciennes.
    /// </summary>
    /// <param name="statut">Filtre facultatif sur le statut ; <c>null</c> pour toutes les candidatures.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    Task<IReadOnlyList<Candidature>> ListerAsync(
        StatutCandidature? statut,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne les candidatures dont la relance planifiée tombe au plus tard à <paramref name="echeanceMax"/>.
    /// </summary>
    /// <remarks>
    /// Il s'agit d'un pré-filtre côté persistance ; la règle métier finale reste
    /// <see cref="Candidature.RelanceEstDue(DateOnly)"/>, appliquée par la couche Application.
    /// </remarks>
    Task<IReadOnlyList<Candidature>> ListerAvecRelanceAsync(
        DateOnly echeanceMax,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne, en entités suivies (modifiables puis enregistrables), les candidatures liées à cette offre, ou
    /// toutes si <paramref name="offreEmploiId"/> est <c>null</c>.
    /// </summary>
    Task<IReadOnlyList<Candidature>> ListerPourMiseAJourAsync(
        Guid? offreEmploiId,
        CancellationToken cancellationToken = default);

    /// <summary>Ajoute une nouvelle candidature (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(Candidature candidature, CancellationToken cancellationToken = default);
}
