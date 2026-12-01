using System.Globalization;
using JobTracker.Application.Common.Options;
using JobTracker.Application.Features.OffresSuggerees.CollecterOffres;
using JobTracker.Application.Features.Recapitulatif;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Service d'arrière-plan qui lance <see cref="CollecterOffresCommand"/> chaque jour à
/// <see cref="OptionsCollecte.HeureLocale"/> dans le fuseau <see cref="OptionsCollecte.FuseauHoraire"/>.
/// </summary>
/// <remarks>
/// <para>
/// Désactivé si <c>Offres:Collecte:Active</c> vaut <c>false</c> ou dans l'environnement <c>Testing</c>.
/// Une collecte en échec est journalisée et n'arrête jamais l'application ; la suivante a lieu le lendemain.
/// </para>
/// <para>
/// L'attente passe par <see cref="TimeProvider"/>, et le calcul de la prochaine exécution
/// (<see cref="CalculerProchaineExecution"/>) est une fonction pure, testée sans attendre.
/// </para>
/// </remarks>
public sealed class CollecteQuotidienneService(
    IServiceScopeFactory scopeFactory,
    IOptions<OptionsCollecte> options,
    IHostEnvironment environnement,
    TimeProvider timeProvider,
    ILogger<CollecteQuotidienneService> logger) : BackgroundService
{
    /// <summary>Nom de l'environnement des tests d'intégration, dans lequel le service ne démarre pas.</summary>
    public const string EnvironnementTests = "Testing";

    /// <summary>Heure utilisée si <see cref="OptionsCollecte.HeureLocale"/> est illisible.</summary>
    public static readonly TimeOnly HeureParDefaut = new(7, 30);

    /// <summary>Identifiant Windows de repli pour le fuseau de l'Est (si l'identifiant IANA est inconnu).</summary>
    public const string FuseauWindowsEst = "Eastern Standard Time";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configuration = options.Value;
        if (!configuration.Active || environnement.IsEnvironment(EnvironnementTests))
        {
            logger.LogInformation("Collecte quotidienne des offres suggérées désactivée.");
            return;
        }

        var fuseau = TrouverFuseau(configuration.FuseauHoraire);
        if (!LireHeure(configuration.HeureLocale, out var heure))
        {
            logger.LogWarning(
                "Heure de collecte « {Heure} » illisible (format attendu : HH:mm) ; {HeureParDefaut} est utilisée.",
                configuration.HeureLocale, HeureParDefaut.ToString("HH:mm", CultureInfo.InvariantCulture));
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var maintenant = timeProvider.GetUtcNow();
            var prochaine = CalculerProchaineExecution(maintenant, heure, fuseau);
            logger.LogInformation(
                "Prochaine collecte des offres suggérées : {Prochaine:u} (fuseau {Fuseau}).", prochaine, fuseau.Id);

            try
            {
                await Task.Delay(prochaine - maintenant, timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await CollecterAsync(stoppingToken);
        }
    }

    /// <summary>
    /// Prochain moment (UTC) strictement postérieur à <paramref name="maintenantUtc"/> où l'heure locale vaut
    /// <paramref name="heureLocale"/> dans <paramref name="fuseau"/> : aujourd'hui si l'heure n'est pas encore passée,
    /// sinon demain.
    /// </summary>
    /// <remarks>
    /// Changements d'heure : une heure qui n'existe pas (passage à l'heure d'été, ex. 02:30 le 8 mars 2026 à
    /// Toronto) est décalée d'une heure ; une heure ambiguë (retour à l'heure normale) prend le décalage standard.
    /// </remarks>
    public static DateTimeOffset CalculerProchaineExecution(
        DateTimeOffset maintenantUtc,
        TimeOnly heureLocale,
        TimeZoneInfo fuseau)
    {
        ArgumentNullException.ThrowIfNull(fuseau);

        var dateLocale = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(maintenantUtc, fuseau).DateTime);

        for (var jours = 0; jours <= 2; jours++)
        {
            var momentLocal = dateLocale.AddDays(jours).ToDateTime(heureLocale, DateTimeKind.Unspecified);
            if (fuseau.IsInvalidTime(momentLocal))
            {
                momentLocal = momentLocal.AddHours(1);
            }

            var candidat = new DateTimeOffset(momentLocal, fuseau.GetUtcOffset(momentLocal)).ToUniversalTime();
            if (candidat > maintenantUtc)
            {
                return candidat;
            }
        }

        // Inatteignable : le lendemain à la même heure est toujours dans le futur.
        return maintenantUtc.AddDays(1);
    }

    /// <summary>
    /// Fuseau horaire par identifiant IANA (pris en charge sur Windows comme sur Linux depuis .NET 6), sinon
    /// <see cref="FuseauWindowsEst"/>, sinon le fuseau local.
    /// </summary>
    public static TimeZoneInfo TrouverFuseau(string? identifiant)
    {
        foreach (var candidat in new[] { identifiant, FuseauWindowsEst })
        {
            if (string.IsNullOrWhiteSpace(candidat))
            {
                continue;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidat.Trim());
            }
            catch (TimeZoneNotFoundException)
            {
                // Identifiant inconnu sur ce système : candidat suivant.
            }
            catch (InvalidTimeZoneException)
            {
                // Données du fuseau corrompues : candidat suivant.
            }
        }

        return TimeZoneInfo.Local;
    }

    /// <summary>Lit une heure « HH:mm » (ou « H:mm ») ; <see cref="HeureParDefaut"/> si elle est illisible.</summary>
    public static bool LireHeure(string? texte, out TimeOnly heure)
    {
        if (TimeOnly.TryParseExact(
                texte?.Trim(),
                new[] { "HH:mm", "H:mm", "HH:mm:ss" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out heure))
        {
            return true;
        }

        heure = HeureParDefaut;
        return false;
    }

    private async Task CollecterAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var resultat = await sender.Send(new CollecterOffresCommand(), stoppingToken);

            logger.LogInformation(
                "Collecte quotidienne terminée ({Fournisseur}) : {Nouvelles} nouvelles offres sur {Trouvees} trouvées, "
                + "{Erreurs} erreurs.",
                resultat.Fournisseur, resultat.Nouvelles, resultat.Trouvees, resultat.Erreurs.Count);

        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application pendant la collecte.
            return;
        }
        catch (Exception ex)
        {
            // Ne jamais arrêter l'hôte : base indisponible, migration manquante, etc.
            logger.LogError(ex, "La collecte quotidienne des offres suggérées a échoué ; nouvel essai demain.");
        }

        // Juste après la collecte, même si elle a échoué : relances et étapes du radar n'en dépendent pas.
        await EnvoyerRecapitulatifAsync(stoppingToken);
    }

    private async Task EnvoyerRecapitulatifAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            if (!scope.ServiceProvider.GetRequiredService<IOptions<OptionsRecapitulatif>>().Value.Active)
            {
                return;
            }

            var envoi = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new EnvoyerRecapitulatifCommand(), stoppingToken);
            logger.LogInformation(
                "Récapitulatif quotidien : {Etat}{Erreurs}",
                envoi.Envoye ? "envoyé" : envoi.Raison ?? "non envoyé",
                envoi.Erreurs.Count > 0 ? " (" + string.Join(" ; ", envoi.Erreurs) + ")" : string.Empty);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application pendant l'envoi.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Le récapitulatif quotidien n'a pas pu être envoyé ; nouvel essai demain.");
        }
    }
}
