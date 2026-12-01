using JobTracker.Application.Common.Options;
using JobTracker.Application.Features.Recapitulatif;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace JobTracker.Application.Tests.Features.Recapitulatif;

/// <summary>Récapitulatif quotidien : ce qui attend une action, et son envoi.</summary>
public class RecapitulatifTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Aujourdhui = new(2026, 12, 1);

    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeEntrepriseRepository _entreprises = new();
    private readonly FakeOffreSuggereeRepository _suggestions = new();
    private readonly FakeEntrepriseRadarRepository _radar = new();
    private readonly FakeServiceAlertes _alertes = new();
    private readonly FakeTimeProvider _temps = new(Maintenant);
    private readonly OptionsRecapitulatif _options = new() { ScoreMin = 70, JoursMax = 21, MaxOffres = 2 };

    private readonly OptionsAlertes _optionsAlertes = new() { Active = true };

    private EnvoyerRecapitulatifCommandHandler Envoyeur() =>
        new(Constructeur(), _alertes, Options.Create(_options), Options.Create(_optionsAlertes));

    private ConstructeurRecapitulatif Constructeur() =>
        new(_candidatures, _offres, _entreprises, _suggestions, _radar, Options.Create(_options), _temps);

    private OffreSuggeree Suggestion(string titre, int? score, int ilYaJours)
    {
        var offre = OffreSuggeree.Creer("Adzuna", Guid.NewGuid().ToString(), titre, "Mirego", "https://exemple.test/" + titre,
            "Extrait", Maintenant.UtcDateTime.AddDays(-ilYaJours), lieu: "Québec");
        if (score is { } s)
        {
            offre.EnregistrerScore(ScoreCorrespondance.Creer(s, [], [], Maintenant.UtcDateTime));
        }

        _suggestions.Offres.Add(offre);
        return offre;
    }

    [Fact]
    public async Task Rassemble_relances_etapes_brouillons_et_meilleures_offres()
    {
        var entreprise = Entreprise.Creer("Desjardins");
        _entreprises.Entreprises.Add(entreprise);
        var offre = OffreEmploi.Creer("Développeur .NET", "Description", entreprise.Id, url: "https://desjardins.test/1");
        _offres.Offres.Add(offre);

        var brouillon = Candidature.Creer(offre.Id);
        _candidatures.Candidatures.Add(brouillon);
        var envoyee = Candidature.Creer(offre.Id);
        envoyee.ChangerStatut(StatutCandidature.Postulee, Aujourdhui.AddDays(-10));
        envoyee.PlanifierRelance(Aujourdhui.AddDays(-2), Aujourdhui.AddDays(-10));
        _candidatures.Candidatures.Add(envoyee);

        var cgi = EntrepriseRadar.Creer("CGI");
        cgi.PrevoirProchaineEtape("Relancer Julie", Aujourdhui.AddDays(-1));
        var plusTard = EntrepriseRadar.Creer("Mirego");
        plusTard.PrevoirProchaineEtape("Appeler", Aujourdhui.AddDays(3));
        var ecartee = EntrepriseRadar.Creer("Coveo");
        ecartee.PrevoirProchaineEtape("Rien", Aujourdhui);
        ecartee.ChangerStatut(StatutRadar.PasPourMoi, Maintenant.UtcDateTime);
        _radar.Entreprises.AddRange([cgi, plusTard, ecartee]);

        Suggestion("A", 92, 1);
        Suggestion("B", 75, 0);
        Suggestion("C", 81, 3);
        Suggestion("Faible", 60, 0);
        Suggestion("Sans score", null, 0);
        Suggestion("Ancienne", 95, 40);
        Suggestion("Ignoree", 90, 0).Ignorer();

        var recap = await Constructeur().ConstruireAsync(CancellationToken.None);

        var relance = Assert.Single(recap.RelancesDues);
        Assert.Equal(("Développeur .NET", "Desjardins", 2), (relance.Titre, relance.Entreprise, relance.Jours));
        var etape = Assert.Single(recap.EtapesRadar);
        Assert.Equal(("CGI", "Relancer Julie", 1), (etape.Entreprise, etape.Action, etape.JoursDeRetard));
        Assert.Equal(brouillon.Id, Assert.Single(recap.CandidaturesAEnvoyer).Id);
        Assert.Equal(["A", "C"], recap.OffresAPostuler.Select(o => o.Titre));
        Assert.Equal(3, recap.NombreOffresAPostuler);
        Assert.Equal(1, recap.OffresAPostuler[0].JoursEnAttente);
        Assert.False(recap.EstVide);
    }

    [Fact]
    public async Task Un_jour_sans_rien_a_faire_n_envoie_rien_sauf_si_force()
    {
        var handler = Envoyeur();

        var resultat = await handler.Handle(new EnvoyerRecapitulatifCommand(), CancellationToken.None);
        Assert.False(resultat.Envoye);
        Assert.Contains("Rien à faire", resultat.Raison);
        Assert.Empty(_alertes.Recapitulatifs);

        var force = await handler.Handle(new EnvoyerRecapitulatifCommand(Force: true), CancellationToken.None);
        Assert.True(force.Envoye);
        Assert.Single(_alertes.Recapitulatifs);
    }

    [Fact]
    public async Task Sans_canal_le_recapitulatif_explique_quoi_configurer()
    {
        Suggestion("A", 92, 0);
        _alertes.Canaux = [];

        var resultat = await Envoyeur()
            .Handle(new EnvoyerRecapitulatifCommand(), CancellationToken.None);

        Assert.False(resultat.Envoye);
        Assert.Contains("Aucun canal", resultat.Raison);
    }

    [Fact]
    public async Task Un_canal_en_panne_est_signale()
    {
        Suggestion("A", 92, 0);
        _alertes.EchecsRetournes.Add("Récapitulatif non envoyé par Faux canal : panne.");

        var resultat = await Envoyeur()
            .Handle(new EnvoyerRecapitulatifCommand(), CancellationToken.None);

        Assert.False(resultat.Envoye);
        Assert.Single(resultat.Erreurs);
    }

    [Fact]
    public async Task Les_jours_se_comptent_en_date_locale_et_jamais_negatifs()
    {
        // 22 h à Montréal le 1er décembre, déjà le 2 décembre en UTC.
        var est = TimeZoneInfo.CreateCustomTimeZone("Est", TimeSpan.FromHours(-5), "Est", "Est");
        var soir = new DateTimeOffset(2026, 12, 2, 3, 0, 0, TimeSpan.Zero);
        var temps = new FakeTimeProvider(soir) { Fuseau = est };
        var offre = OffreSuggeree.Creer("Adzuna", "1", "Développeur", "Mirego", "https://exemple.test/1", "Extrait",
            soir.UtcDateTime.AddHours(-2), lieu: "Québec");
        offre.EnregistrerScore(ScoreCorrespondance.Creer(90, [], [], soir.UtcDateTime));
        _suggestions.Offres.Add(offre);

        var recap = await new ConstructeurRecapitulatif(_candidatures, _offres, _entreprises, _suggestions, _radar, Options.Create(_options), temps)
            .ConstruireAsync(CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 12, 1), recap.Jour);
        Assert.Equal(0, Assert.Single(recap.OffresAPostuler).JoursEnAttente);
    }

    [Fact]
    public async Task Les_alertes_coupees_coupent_l_envoi_automatique_mais_pas_l_envoi_demande()
    {
        Suggestion("Développeur", 90, 0);
        _optionsAlertes.Active = false;

        var automatique = await Envoyeur().Handle(new EnvoyerRecapitulatifCommand(), CancellationToken.None);
        Assert.False(automatique.Envoye);
        Assert.Empty(_alertes.Recapitulatifs);

        var demande = await Envoyeur().Handle(new EnvoyerRecapitulatifCommand(Force: true), CancellationToken.None);
        Assert.True(demande.Envoye);
    }
}
