using JobTracker.Application.Abstractions.ContratsPublics;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Radar;
using JobTracker.Application.Features.Radar.Contrats;
using JobTracker.Application.Features.Radar.CourrielSpontane;
using JobTracker.Application.Features.Radar.NoterDemarche;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.Radar;

/// <summary>Phase 2 du radar : chronologie, contrats publics et courriel spontané.</summary>
public class RadarSuiviTests
{
    private readonly FakeEntrepriseRadarRepository _favoris = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _temps = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Noter_une_etape_l_ajoute_a_la_chronologie_et_fait_suivre_le_statut()
    {
        var favori = EntrepriseRadar.Creer("CGI");
        _favoris.Entreprises.Add(favori);
        var hier = _temps.GetUtcNow().UtcDateTime.AddDays(-1);

        var dto = await new NoterDemarcheRadarCommandHandler(_favoris, _unitOfWork, _temps)
            .Handle(new NoterDemarcheRadarCommand(favori.Id, EtapeRadar.CvEnvoye, "Pour le poste .NET", hier), CancellationToken.None);

        Assert.Equal(StatutRadar.CandidatureEnvoyee, dto.Statut);
        var cv = Assert.Single(dto.Evenements, e => e.Etape == EtapeRadar.CvEnvoye);
        Assert.Equal("Pour le poste .NET", cv.Description);
        Assert.Equal(hier, cv.SurvenuLeUtc);
        Assert.Single(dto.Evenements, e => e.Automatique);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public void Une_note_sans_texte_est_refusee_par_la_validation()
    {
        var validateur = new NoterDemarcheRadarCommandValidator();

        Assert.False(validateur.Validate(new NoterDemarcheRadarCommand(Guid.NewGuid(), EtapeRadar.Note, " ")).IsValid);
        Assert.True(validateur.Validate(new NoterDemarcheRadarCommand(Guid.NewGuid(), EtapeRadar.Entretien, null)).IsValid);
        Assert.False(validateur.Validate(new NoterDemarcheRadarCommand(Guid.NewGuid(), EtapeRadar.ChangementStatut, null)).IsValid);
    }

    [Fact]
    public async Task La_prochaine_etape_est_enregistree_et_une_etape_retiree()
    {
        var favori = EntrepriseRadar.Creer("CGI");
        _favoris.Entreprises.Add(favori);
        var note = favori.NoterDemarche(EtapeRadar.Note, "Erreur", _temps.GetUtcNow().UtcDateTime, _temps.GetUtcNow().UtcDateTime);

        await new PrevoirProchaineEtapeRadarCommandHandler(_favoris, _unitOfWork)
            .Handle(new PrevoirProchaineEtapeRadarCommand(favori.Id, "Relancer Julie", new DateOnly(2026, 12, 8)), CancellationToken.None);
        await new RetirerDemarcheRadarCommandHandler(_favoris, _unitOfWork)
            .Handle(new RetirerDemarcheRadarCommand(favori.Id, note.Id), CancellationToken.None);

        Assert.Equal("Relancer Julie", favori.ProchaineAction);
        Assert.Empty(favori.Evenements);
        await Assert.ThrowsAsync<NotFoundException>(() => new RetirerDemarcheRadarCommandHandler(_favoris, _unitOfWork)
            .Handle(new RetirerDemarcheRadarCommand(favori.Id, note.Id), CancellationToken.None));
    }

    [Theory]
    [InlineData("cgi", "groupe cgi", true)]
    [InlineData("banque nationale du canada", "banque nationale", true)]
    [InlineData("banque nationale du canada", "canada", false)]
    [InlineData("bell", "campbell", false)]
    [InlineData("", "cgi", false)]
    public void Un_nom_generique_d_un_seul_mot_ne_correspond_pas_a_tout(string cherche, string trouve, bool attendu) =>
        Assert.Equal(attendu, CorrespondanceNoms.Correspondent(cherche, trouve));

    [Fact]
    public async Task Les_contrats_publics_sont_croises_avec_les_entreprises()
    {
        var service = new FakeServiceContrats(new ContratsPublicsRecents(
        [
            new ContratPublic("CGI INC.", "Hydro-Québec", "Maintenance applicative", 450_000m, new DateOnly(2026, 11, 12)),
            new ContratPublic("Groupe CGI", "Ville de Laval", "Portail citoyen", 90_000m, new DateOnly(2026, 11, 20)),
            new ContratPublic("Autre fournisseur", "SAAQ", "Réseau", 10_000m, new DateOnly(2026, 11, 1)),
        ], "SEAO", null));

        var signal = await new SignalerContratsPublicsQueryHandler(service)
            .Handle(new SignalerContratsPublicsQuery(["CGI", "Mirego"]), CancellationToken.None);

        var cgi = Assert.Single(signal.Entreprises);
        Assert.Equal("CGI", cgi.Nom);
        Assert.Equal(["Ville de Laval", "Hydro-Québec"], cgi.Contrats.Select(c => c.Acheteur));
        Assert.Equal("SEAO", signal.Source);
    }

    [Fact]
    public async Task Une_source_de_contrats_indisponible_donne_son_message()
    {
        var signal = await new SignalerContratsPublicsQueryHandler(new FakeServiceContrats(new ContratsPublicsRecents([], null, "SEAO injoignable")))
            .Handle(new SignalerContratsPublicsQuery(["CGI"]), CancellationToken.None);

        Assert.Empty(signal.Entreprises);
        Assert.Equal("SEAO injoignable", signal.Erreur);
    }

    [Fact]
    public async Task Le_courriel_spontane_separe_l_objet_et_vise_le_contact()
    {
        var favori = EntrepriseRadar.Creer("CGI");
        favori.MettreAJourFiche(null, null, null, "Julie Roy", "Recruteuse TI", "julie.roy@exemple.test", null, "Elle recrute en <notes>.NET</notes>.");
        _favoris.Entreprises.Add(favori);
        var profil = new FakeProfilRepository();
        var p = Profil.Creer("Rabi Marhoum", "Développeur full stack .NET", "CV", 5);
        p.AjouterCompetence(Competence.Creer("C#", 5));
        await profil.AjouterAsync(p);
        var ia = new FakeServiceIa { TexteRetourne = "Objet : Candidature spontanée – développeur .NET\n\nBonjour Julie,\n\nCorps du courriel.\n\nRabi Marhoum" };

        var courriel = await new RedigerCourrielSpontaneCommandHandler(_favoris, profil, ia)
            .Handle(new RedigerCourrielSpontaneCommand(favori.Id), CancellationToken.None);

        Assert.Equal("Candidature spontanée – développeur .NET", courriel.Objet);
        Assert.StartsWith("Bonjour Julie,", courriel.Corps, StringComparison.Ordinal);
        Assert.Equal("julie.roy@exemple.test", courriel.Destinataire);
        Assert.StartsWith(RedigerCourrielSpontaneCommandHandler.EnteteDemande, ia.DerniereDemande, StringComparison.Ordinal);
        Assert.Contains("- Destinataire : Julie Roy (Recruteuse TI)", ia.DerniereDemande, StringComparison.Ordinal);
        // Les balises des notes sont retirées : le texte de l'utilisateur ne peut pas sortir de son bloc.
        Assert.Contains("Elle recrute en .NET.", ia.DerniereDemande, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_ligne_objet_un_objet_par_defaut_est_propose()
    {
        var courriel = RedigerCourrielSpontaneCommandHandler.Decouper("Bonjour,\n\nTexte.", EntrepriseRadar.Creer("Mirego"));

        Assert.Equal("Candidature spontanée – Mirego", courriel.Objet);
        Assert.Equal("Bonjour,\n\nTexte.", courriel.Corps);
    }

    private sealed class FakeServiceContrats(ContratsPublicsRecents recents) : IServiceContratsPublics
    {
        public Task<ContratsPublicsRecents> ObtenirAsync(CancellationToken cancellationToken = default) => Task.FromResult(recents);
    }
}
