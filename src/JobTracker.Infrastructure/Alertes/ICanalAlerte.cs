using JobTracker.Application.Dtos;
using JobTracker.Application.Abstractions.Alertes;

namespace JobTracker.Infrastructure.Alertes;

/// <summary>Canal d'envoi d'une alerte (courriel, ntfy…).</summary>
public interface ICanalAlerte
{
    /// <summary>Nom affiché du canal.</summary>
    string Nom { get; }

    /// <summary>Envoie l'alerte ; lève une exception si l'envoi échoue.</summary>
    Task EnvoyerAsync(IReadOnlyList<OffreAlerte> offres, int seuil, CancellationToken cancellationToken);

    /// <summary>Envoie le récapitulatif du jour ; lève une exception si l'envoi échoue.</summary>
    Task EnvoyerRecapitulatifAsync(RecapitulatifDto recapitulatif, CancellationToken cancellationToken);
}
