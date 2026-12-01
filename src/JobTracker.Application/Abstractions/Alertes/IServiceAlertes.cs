using JobTracker.Application.Dtos;

namespace JobTracker.Application.Abstractions.Alertes;

/// <summary>
/// Envoie les alertes des offres au score élevé sur les canaux configurés (courriel, notification ntfy).
/// </summary>
/// <remarks>
/// Ne lève jamais d'exception pour un canal en panne : chaque échec est retourné sous forme de message, pour que
/// la collecte des offres continue et signale le problème.
/// </remarks>
public interface IServiceAlertes
{
    /// <summary>Noms des canaux configurés (vide si aucun n'est configuré).</summary>
    IReadOnlyList<string> Canaux { get; }

    /// <summary>
    /// Envoie une alerte qui regroupe <paramref name="offres"/> (déjà triées, meilleur score en premier).
    /// </summary>
    /// <param name="offres">Offres à signaler ; rien n'est envoyé si la liste est vide.</param>
    /// <param name="seuil">Score minimal qui a déclenché l'alerte, rappelé dans le message.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Un message par canal en échec ; vide si tout a été envoyé.</returns>
    Task<IReadOnlyList<string>> EnvoyerAsync(
        IReadOnlyList<OffreAlerte> offres,
        int seuil,
        CancellationToken cancellationToken = default);

    /// <summary>Envoie le récapitulatif du jour sur chaque canal configuré.</summary>
    /// <returns>Un message par canal en échec ; vide si tout a été envoyé.</returns>
    Task<IReadOnlyList<string>> EnvoyerRecapitulatifAsync(
        RecapitulatifDto recapitulatif,
        CancellationToken cancellationToken = default);
}
