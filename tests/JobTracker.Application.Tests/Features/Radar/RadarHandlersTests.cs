using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Radar.AjouterFavori;
using JobTracker.Application.Features.Radar.ModifierFavori;
using JobTracker.Application.Features.Radar.RechercherEntreprises;
using JobTracker.Application.Features.Radar.SupprimerFavori;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobTracker.Application.Tests.Features.Radar;

public class RadarHandlersTests
{
    private readonly FakeFournisseurOffres _fournisseur = new() { Nom = "Adzuna" };
    private readonly FakeEntrepriseRadarRepository _favoris = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _temps = new(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));

    private static OffreExterne Offre(string id, string entreprise, string titre = "Développeur .NET", int jour = 28, string lieu = "Laval") =>
        new(id, titre, entreprise, lieu, $"https://exemple.test/{id}", "extrait", new DateOnly(2026, 11, jour));

    private RechercherEntreprisesRadarCommandHandler Handler(params IFournisseurOffres[] autres) =>
        new([_fournisseur, .. autres], _favoris, _unitOfWork, _temps, NullLogger<RechercherEntreprisesRadarCommandHandler>.Instance);

    [Fact]
    public async Task Regroupe_les_offres_par_employeur_et_classe_par_nombre_d_offres()
    {
        _fournisseur.Offres.AddRange(
        [
            Offre("1", "Desjardins", "Développeur .NET", 25),
            Offre("2", "Desjardins inc.", "Analyste-programmeur", 29, "Lévis"),
            Offre("3", "CGI", "Développeur Java"),
            Offre("4", "Desjardins", "Développeur .NET", 27),
        ]);

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand("Laval", "ca", null, null), CancellationToken.None);
        Assert.False(resultat.AucuneSource);

        Assert.Equal(["Desjardins", "CGI"], resultat.Entreprises.Select(e => e.Nom));
        var desjardins = resultat.Entreprises[0];
        Assert.Equal(3, desjardins.NombreOffres);
        Assert.Equal(["Analyste-programmeur", "Développeur .NET"], desjardins.Postes);
        Assert.Equal(["Lévis", "Laval"], desjardins.Lieux);
        Assert.Equal(new DateOnly(2026, 11, 29), desjardins.DerniereOffre);
        Assert.Equal("https://exemple.test/2", desjardins.UrlOffre);
        Assert.Equal(["Adzuna"], desjardins.Sources);
        Assert.Equal(4, resultat.NombreOffres);
    }

    [Fact]
    public async Task Une_offre_trouvee_par_plusieurs_intitules_n_est_comptee_qu_une_fois()
    {
        _fournisseur.Offres.Add(Offre("1", "Desjardins"));

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand("", null, null, "21232"), CancellationToken.None);

        Assert.Equal(3, _fournisseur.Criteres.Count);
        Assert.Equal(1, resultat.Entreprises.Single().NombreOffres);
    }

    [Fact]
    public async Task Ecarte_les_employeurs_anonymes()
    {
        _fournisseur.Offres.AddRange([Offre("1", "Confidentiel"), Offre("2", " "), Offre("3", "Employeur confidentiel"), Offre("4", "Mirego")]);

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand(null, null, null, null), CancellationToken.None);

        Assert.Equal(["Mirego"], resultat.Entreprises.Select(e => e.Nom));
    }

    [Fact]
    public async Task Signale_une_source_en_panne_sans_arreter_les_autres()
    {
        _fournisseur.LieuxEnPanne.Add("Laval");
        var jooble = new FakeFournisseurOffres { Nom = "Jooble" };
        jooble.Offres.Add(Offre("j1", "Mirego"));

        var resultat = await Handler(jooble).Handle(new RechercherEntreprisesRadarCommand("Laval", null, ".NET", null), CancellationToken.None);

        Assert.Equal(["Mirego"], resultat.Entreprises.Select(e => e.Nom));
        Assert.Equal(["Adzuna : Source simulée en panne pour Laval."], resultat.Erreurs);
    }

    [Fact]
    public async Task Enregistre_les_offres_des_favoris_retrouves_et_donne_la_tendance()
    {
        var favori = EntrepriseRadar.Creer("Desjardins");
        favori.EnregistrerOffresActives(
            1, RechercherEntreprisesRadarCommandHandler.CleCriteres("ca", null, null, null), new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc));
        favori.ChangerStatut(StatutRadar.Contactee, _temps.GetUtcNow().UtcDateTime);
        _favoris.Entreprises.Add(favori);
        _fournisseur.Offres.AddRange([Offre("1", "Desjardins inc."), Offre("2", "Desjardins"), Offre("3", "CGI")]);

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand(null, null, null, null), CancellationToken.None);

        var desjardins = resultat.Entreprises.Single(e => e.Nom.StartsWith("Desjardins", StringComparison.Ordinal));
        Assert.Equal(favori.Id, desjardins.FavoriId);
        Assert.Equal(StatutRadar.Contactee, desjardins.Statut);
        Assert.Equal(1, desjardins.Tendance);
        Assert.Equal(2, favori.OffresActives);
        Assert.Null(resultat.Entreprises.Single(e => e.Nom == "CGI").FavoriId);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Un_favori_couvrant_plusieurs_groupes_est_observe_une_seule_fois()
    {
        var desjardins = EntrepriseRadar.Creer("Desjardins");
        var assurances = EntrepriseRadar.Creer("Desjardins Assurances");
        _favoris.Entreprises.AddRange([desjardins, assurances]);
        _fournisseur.Offres.AddRange(
        [
            Offre("1", "Desjardins"), Offre("2", "Desjardins"), Offre("3", "Desjardins"),
            Offre("4", "Desjardins Assurances"), Offre("5", "Desjardins Assurances"),
            Offre("6", "Mouvement Desjardins"),
        ]);

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand(null, null, null, null), CancellationToken.None);

        // Nom identique en priorité : chaque groupe va au bon favori ; « Mouvement Desjardins » rejoint Desjardins.
        Assert.Equal(4, desjardins.OffresActives);
        Assert.Equal(2, assurances.OffresActives);
        Assert.Equal(assurances.Id, resultat.Entreprises.Single(e => e.Nom == "Desjardins Assurances").FavoriId);
        Assert.Equal(desjardins.Id, resultat.Entreprises.Single(e => e.Nom == "Mouvement Desjardins").FavoriId);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);

        // Même recherche, mêmes résultats : la tendance est stable, pas faussée par l'ordre des groupes.
        await Handler().Handle(new RechercherEntreprisesRadarCommand(null, null, null, null), CancellationToken.None);
        Assert.Equal(4, desjardins.OffresActives);
        Assert.Null(desjardins.Tendance);
    }

    [Fact]
    public async Task Une_source_en_panne_n_est_plus_interrogee_pour_les_intitules_suivants()
    {
        _fournisseur.LieuxEnPanne.Add("Laval");

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand("Laval", null, null, "21232"), CancellationToken.None);

        Assert.Single(_fournisseur.Criteres);
        Assert.Single(resultat.Erreurs);
    }

    [Fact]
    public async Task La_meme_annonce_sur_deux_sources_n_est_comptee_qu_une_fois()
    {
        var jooble = new FakeFournisseurOffres { Nom = "Jooble" };
        _fournisseur.Offres.Add(Offre("a1", "Mirego"));
        jooble.Offres.Add(Offre("a1", "Mirego") with { IdExterne = "j-77" });

        var resultat = await Handler(jooble).Handle(new RechercherEntreprisesRadarCommand(null, null, null, null), CancellationToken.None);

        Assert.Equal(1, resultat.Entreprises.Single().NombreOffres);
    }

    [Fact]
    public void La_cle_des_criteres_ignore_la_casse_et_les_espaces()
    {
        Assert.Equal(
            RechercherEntreprisesRadarCommandHandler.CleCriteres("ca", " Montréal ", "21232", "Banque"),
            RechercherEntreprisesRadarCommandHandler.CleCriteres("ca", "montréal", "21232 ", "banque"));
    }

    [Fact]
    public async Task Sans_favori_retrouve_rien_n_est_sauvegarde()
    {
        _fournisseur.Offres.Add(Offre("1", "CGI"));

        await Handler().Handle(new RechercherEntreprisesRadarCommand(null, null, null, null), CancellationToken.None);

        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Ne_cherche_pas_dans_les_sources_qui_ne_couvrent_pas_le_pays()
    {
        _fournisseur.PaysPris = ["ca"];

        var resultat = await Handler().Handle(new RechercherEntreprisesRadarCommand(null, "ma", null, null), CancellationToken.None);

        Assert.Empty(_fournisseur.Criteres);
        Assert.Empty(resultat.Entreprises);
        // La recherche vide dit pourquoi : aucune source ne couvre ce pays (ce n'est pas une panne).
        Assert.True(resultat.AucuneSource);
        Assert.Empty(resultat.Erreurs);
    }

    [Theory]
    [InlineData("21232", null, new[] { "développeur logiciel", "programmeur", "software developer" })]
    [InlineData("21232", "banque", new[] { "développeur logiciel banque", "programmeur banque", "software developer banque" })]
    [InlineData(null, "  .NET ", new[] { ".NET" })]
    [InlineData(null, null, new[] { "développeur", "analyste informatique" })]
    public void Les_intitules_viennent_du_code_cnp_et_du_secteur(string? cnp, string? secteur, string[] attendus)
    {
        Assert.Equal(attendus, RechercherEntreprisesRadarCommandHandler.Intitules(cnp, secteur));
    }

    [Theory]
    [InlineData("21232", null, "us", new[] { "software developer", "software programmer", ".NET developer" })]
    [InlineData("21232", null, "ae", new[] { "software developer", "software programmer", ".NET developer" })]
    [InlineData("21232", null, "ma", new[] { "développeur logiciel", "programmeur", "software developer" })]
    [InlineData("21234", "banque", "fr", new[] { "développeur web banque", "développeur full stack banque", "web developer banque" })]
    [InlineData("21222", null, "ca", new[] { "analyste des systèmes", "administrateur systèmes", "DevOps" })]
    [InlineData(null, null, "gb", new[] { "software developer", "IT analyst" })]
    [InlineData(null, null, "be", new[] { "développeur", "analyste informatique" })]
    public void Le_metier_se_cherche_dans_la_langue_des_offres_du_pays(string? cnp, string? secteur, string pays, string[] attendus)
    {
        Assert.Equal(attendus, RechercherEntreprisesRadarCommandHandler.Intitules(cnp, secteur, pays));
    }

    [Fact]
    public void Le_validateur_refuse_un_code_cnp_ou_un_pays_inconnu()
    {
        var validateur = new RechercherEntreprisesRadarCommandValidator();

        Assert.False(validateur.Validate(new RechercherEntreprisesRadarCommand(null, null, null, "99999")).IsValid);
        Assert.False(validateur.Validate(new RechercherEntreprisesRadarCommand(null, "zz", null, null)).IsValid);
        Assert.True(validateur.Validate(new RechercherEntreprisesRadarCommand("Joliette", "ca", "banque", "21232")).IsValid);
    }

    [Fact]
    public async Task Ajouter_un_favori_deja_present_retourne_le_meme_identifiant()
    {
        var handler = new AjouterFavoriRadarCommandHandler(_favoris, _unitOfWork, _temps);

        var premier = await handler.Handle(new AjouterFavoriRadarCommand("CGI", "Montréal", null, 6), CancellationToken.None);
        var second = await handler.Handle(new AjouterFavoriRadarCommand("CGI inc.", null, null, null), CancellationToken.None);

        Assert.Equal(premier, second);
        Assert.Single(_favoris.Entreprises);
        Assert.Equal(6, _favoris.Entreprises[0].OffresActives);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Modifier_un_favori_change_le_statut_et_le_contact()
    {
        var favori = EntrepriseRadar.Creer("CGI");
        _favoris.Entreprises.Add(favori);

        await new ModifierFavoriRadarCommandHandler(_favoris, _unitOfWork, _temps).Handle(
            new ModifierFavoriRadarCommand(favori.Id, StatutRadar.CandidatureEnvoyee, "Montréal", null, null,
                "Julie Roy", "Recruteuse", "julie.roy@exemple.com", null, "Candidature spontanée envoyée."),
            CancellationToken.None);

        Assert.Equal(StatutRadar.CandidatureEnvoyee, favori.Statut);
        Assert.Equal("Julie Roy", favori.ContactNom);
        Assert.Equal("À contacter → Candidature envoyée", Assert.Single(favori.Evenements).Description);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Modifier_ou_supprimer_un_favori_inconnu_leve_NotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => new ModifierFavoriRadarCommandHandler(_favoris, _unitOfWork, _temps).Handle(
            new ModifierFavoriRadarCommand(Guid.NewGuid(), StatutRadar.AContacter, null, null, null, null, null, null, null, null),
            CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new SupprimerFavoriRadarCommandHandler(_favoris, _unitOfWork).Handle(
            new SupprimerFavoriRadarCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
