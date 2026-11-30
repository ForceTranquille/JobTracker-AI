using JobTracker.Application.Abstractions.Alertes;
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

        var erreurs = new List<string>();
        foreach (var canal in _canaux)
        {
            try
            {
                await canal.EnvoyerAsync(offres, seuil, cancellationToken);
                logger.LogInformation("Alerte envoyée par {Canal} ({Nombre} offres).", canal.Nom, offres.Count);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Alerte non envoyée par {Canal}.", canal.Nom);
                erreurs.Add($"Alerte non envoyée par {canal.Nom} : {ex.Message}");
            }
        }

        return erreurs;
    }
}
