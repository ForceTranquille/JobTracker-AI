using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Options;
using JobTracker.Application.Common.Temps;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace JobTracker.Application.Features.Recapitulatif;

/// <summary>Requête qui construit le récapitulatif du jour.</summary>
public sealed record ObtenirRecapitulatifQuery : IRequest<RecapitulatifDto>;

/// <summary>Commande qui envoie le récapitulatif du jour par les canaux des alertes (courriel, ntfy).</summary>
/// <param name="Force">Envoyer même s'il n'y a rien à faire (bouton « M'envoyer le récapitulatif »).</param>
public sealed record EnvoyerRecapitulatifCommand(bool Force = false) : IRequest<EnvoiRecapitulatifDto>;

/// <summary>
/// Construit le récapitulatif : relances dues, prochaines étapes du radar arrivées à échéance, candidatures
/// préparées mais pas envoyées, et meilleures offres suggérées encore sans candidature.
/// </summary>
public sealed class ConstructeurRecapitulatif(
    ICandidatureRepository candidatures,
    IOffreEmploiRepository offres,
    IEntrepriseRepository entreprises,
    IOffreSuggereeRepository suggestions,
    IEntrepriseRadarRepository radar,
    IOptions<OptionsRecapitulatif> options,
    TimeProvider timeProvider)
{
    /// <summary>Construit le récapitulatif de la date du jour.</summary>
    public async Task<RecapitulatifDto> ConstruireAsync(CancellationToken cancellationToken)
    {
        var parametres = options.Value;
        var aujourdhui = timeProvider.Aujourdhui();
        var scoreMin = Math.Clamp(parametres.ScoreMin, 0, 100);

        // Jours écoulés, jamais négatifs (horloge légèrement en avance, date saisie dans le futur).
        int JoursDepuis(DateOnly date) => Math.Max(0, aujourdhui.DayNumber - date.DayNumber);

        // Titre et employeur des candidatures : elles ne gardent que l'identifiant de l'offre.
        var offresParId = (await offres.ListerAsync(null, cancellationToken)).ToDictionary(o => o.Id);
        var nomsEntreprises = (await entreprises.ListerAsync(cancellationToken)).ToDictionary(e => e.Id, e => e.Nom);
        CandidatureRecapDto Recap(Domain.Entities.Candidature c, DateOnly depuis)
        {
            var offre = offresParId.GetValueOrDefault(c.OffreEmploiId);
            var entreprise = offre is null ? null : nomsEntreprises.GetValueOrDefault(offre.EntrepriseId);
            return new CandidatureRecapDto(
                c.Id, offre?.Titre ?? "Offre supprimée", entreprise ?? "Entreprise inconnue", offre?.Url, depuis, JoursDepuis(depuis));
        }

        var relances = (await candidatures.ListerAvecRelanceAsync(aujourdhui, cancellationToken))
            .Where(c => c.RelanceEstDue(aujourdhui))
            .OrderBy(c => c.DateRelance)
            .Select(c => Recap(c, c.DateRelance!.Value))
            .ToList();

        var brouillons = (await candidatures.ListerAsync(StatutCandidature.Brouillon, cancellationToken))
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => Recap(c, timeProvider.DateLocale(c.CreatedAtUtc)))
            .ToList();

        var etapes = (await radar.ListerAsync(cancellationToken))
            .Where(f => f.ProchaineAction is not null && f.ProchaineActionLe is { } le && le <= aujourdhui && f.Statut != StatutRadar.PasPourMoi)
            .Select(f => new EtapeRadarRecapDto(f.Id, f.Nom, f.ProchaineAction!, f.ProchaineActionLe!.Value, aujourdhui.DayNumber - f.ProchaineActionLe.Value.DayNumber))
            .OrderByDescending(e => e.JoursDeRetard)
            .ThenBy(e => e.Entreprise, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var limiteAge = aujourdhui.AddDays(-Math.Max(1, parametres.JoursMax));
        var retenues = (await suggestions.ListerAsync(StatutSuggestion.Nouvelle, scoreMin, cancellationToken))
            .Where(o => o.Score is not null && timeProvider.DateLocale(o.CollecteeLeUtc) >= limiteAge)
            .OrderByDescending(o => o.Score!.Valeur)
            .ThenByDescending(o => o.CollecteeLeUtc)
            .ToList();
        var offresAPostuler = retenues
            .Take(Math.Max(1, parametres.MaxOffres))
            .Select(o => new OffreRecapDto(
                o.Id, o.Titre, o.NomEntreprise, o.Lieu, o.Score!.Valeur, o.Url, o.ModeTravail,
                JoursDepuis(timeProvider.DateLocale(o.CollecteeLeUtc))))
            .ToList();

        return new RecapitulatifDto(aujourdhui, relances, etapes, brouillons, offresAPostuler, retenues.Count, scoreMin);
    }
}

/// <summary>Retourne le récapitulatif du jour.</summary>
public sealed class ObtenirRecapitulatifQueryHandler(ConstructeurRecapitulatif constructeur)
    : IRequestHandler<ObtenirRecapitulatifQuery, RecapitulatifDto>
{
    /// <inheritdoc />
    public Task<RecapitulatifDto> Handle(ObtenirRecapitulatifQuery request, CancellationToken cancellationToken) =>
        constructeur.ConstruireAsync(cancellationToken);
}

/// <summary>
/// Envoie le récapitulatif par les canaux des alertes. Rien n'est envoyé un jour sans rien à faire (sauf
/// <see cref="EnvoyerRecapitulatifCommand.Force"/> ou <see cref="OptionsRecapitulatif.EnvoyerSiVide"/>), ni sans
/// canal configuré ; un canal en panne est signalé sans exception.
/// </summary>
public sealed class EnvoyerRecapitulatifCommandHandler(
    ConstructeurRecapitulatif constructeur,
    IServiceAlertes alertes,
    IOptions<OptionsRecapitulatif> options,
    IOptions<OptionsAlertes> optionsAlertes) : IRequestHandler<EnvoyerRecapitulatifCommand, EnvoiRecapitulatifDto>
{
    /// <inheritdoc />
    public async Task<EnvoiRecapitulatifDto> Handle(EnvoyerRecapitulatifCommand request, CancellationToken cancellationToken)
    {
        var recapitulatif = await constructeur.ConstruireAsync(cancellationToken);

        // Les alertes coupées (« Alertes:Active » à false) coupent aussi l'envoi automatique ; « Envoyer maintenant » reste possible.
        if (!request.Force && !optionsAlertes.Value.Active)
        {
            return new EnvoiRecapitulatifDto(false, "Alertes désactivées : aucun récapitulatif envoyé.", [], recapitulatif);
        }

        if (recapitulatif.EstVide && !request.Force && !options.Value.EnvoyerSiVide)
        {
            return new EnvoiRecapitulatifDto(false, "Rien à faire aujourd'hui : aucun récapitulatif envoyé.", [], recapitulatif);
        }

        if (alertes.Canaux.Count == 0)
        {
            return new EnvoiRecapitulatifDto(
                false, "Aucun canal configuré : activez le courriel ou ntfy dans la section « Alertes » de la configuration.", [], recapitulatif);
        }

        var erreurs = await alertes.EnvoyerRecapitulatifAsync(recapitulatif, cancellationToken);
        return new EnvoiRecapitulatifDto(erreurs.Count < alertes.Canaux.Count, null, erreurs, recapitulatif);
    }
}
