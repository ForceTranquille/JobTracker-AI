using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Dtos;
using Microsoft.Extensions.Logging;

namespace JobTracker.Infrastructure.Alertes;

/// <summary>
/// Envoie chaque alerte sur tous les canaux configurés ; un canal en panne n'empêche pas les autres.
/// </summary>
public sealed class ServiceAlertes(IEnumerable<ICanalAlerte> canaux, ILogger<ServiceAlertes> logger) : IServiceAlertes
{
    private readonly IReadOnlyList<ICanalAlerte> _canaux = canaux.ToList();

    /// <inheritdoc />
    public IReadOnlyList<string> Canaux => _canaux.Select(c => c.Nom).ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> EnvoyerAsync(
        IReadOnlyList<OffreAlerte> offres,
        int seuil,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(offres);
        if (offres.Count == 0)
        {
            return [];
        }

        if (_canaux.Count == 0)
        {
            logger.LogInformation(
                "{Nombre} offres à {Seuil} % ou plus, mais aucun canal d'alerte n'est configuré (Alertes:Courriel, Alertes:Ntfy).",
                offres.Count, seuil);
            return [];
        }

        return await EnvoyerPartoutAsync(c => c.EnvoyerAsync(offres, seuil, cancellationToken), "Alerte envoyée", "Alerte non envoyée", offres.Count, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> EnvoyerRecapitulatifAsync(
        RecapitulatifDto recapitulatif,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recapitulatif);
        if (_canaux.Count == 0)
        {
            logger.LogInformation("Récapitulatif prêt, mais aucun canal d'alerte n'est configuré (Alertes:Courriel, Alertes:Ntfy).");
            return [];
        }

        var elements = recapitulatif.RelancesDues.Count + recapitulatif.EtapesRadar.Count
            + recapitulatif.CandidaturesAEnvoyer.Count + recapitulatif.OffresAPostuler.Count;
        return await EnvoyerPartoutAsync(c => c.EnvoyerRecapitulatifAsync(recapitulatif, cancellationToken), "Récapitulatif envoyé", "Récapitulatif non envoyé", elements, cancellationToken);
    }

    /// <summary>Envoie sur chaque canal ; un canal en panne est journalisé et retourné sous forme de message.</summary>
    private async Task<IReadOnlyList<string>> EnvoyerPartoutAsync(
        Func<ICanalAlerte, Task> envoyer,
        string reussite,
        string echec,
        int elements,
        CancellationToken cancellationToken)
    {
        var erreurs = new List<string>();
        foreach (var canal in _canaux)
        {
            try
            {
                await envoyer(canal);
                logger.LogInformation("{Reussite} par {Canal} ({Nombre} éléments).", reussite, canal.Nom, elements);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "{Echec} par {Canal}.", echec, canal.Nom);
                erreurs.Add($"{echec} par {canal.Nom} : {ex.Message}");
            }
        }

        return erreurs;
    }
}
