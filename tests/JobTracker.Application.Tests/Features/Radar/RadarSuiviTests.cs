using JobTracker.Application.Abstractions.ContratsPublics;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.LinkedIn;
using JobTracker.Application.Features.Radar.Contacts;
using JobTracker.Application.Features.Radar.Contrats;
using JobTracker.Application.Features.Radar.CourrielSpontane;
using JobTracker.Application.Features.Radar.NoterDemarche;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.Radar;

/// <summary>Phase 2 du radar : chronologie, relations LinkedIn, contrats publics et courriel spontané.</summary>
public class RadarSuiviTests
{
    private readonly FakeEntrepriseRadarRepository _favoris = new();
    private readonly FakeContactLinkedInRepository _contacts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _temps = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    private const string ExportLinkedIn = """
        Notes:
        "When exporting your connection data, you may notice that some of the email addresses are missing."

        First Name,Last Name,URL,Email Address,Company,Position,Connected On
        Julie,Roy,https://www.linkedin.com/in/julie-roy,,CGI inc.,"Recruteuse TI, acquisition de talents",12 Mar 2024
        Marc,Tremblay,https://www.linkedin.com/in/marc,,Desjardins,Développeur .NET,03 Jan 2023
        ,,,,Anonyme,,
        Sophie,,https://www.linkedin.com/in/sophie,,Mouvement Desjardins,Gestionnaire RH,
        """;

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

    [Fact]
    public void Le_lecteur_trouve_l_entete_apres_les_notes_et_lit_les_champs_entre_guillemets()
    {
        var lignes = LecteurConnectionsLinkedIn.Lire(ExportLinkedIn)!;

        Assert.Equal(4, lignes.Count);
        Assert.Equal("Recruteuse TI, acquisition de talents", lignes[0].Poste);
        Assert.Equal(new DateOnly(2024, 3, 12), lignes[0].ConnecteLe);
        Assert.Equal("CGI inc.", lignes[0].Entreprise);
        Assert.Null(LecteurConnectionsLinkedIn.Lire("nom,courriel\nx,y"));
    }

    [Fact]
    public async Task L_import_remplace_les_relations_et_ignore_les_lignes_sans_nom()
    {
        _contacts.Contacts.Add(ContactLinkedIn.Creer("Ancien", "Contact", "X", null, null, null));

        var bilan = await new ImporterContactsLinkedInCommandHandler(_contacts, _unitOfWork)
            .Handle(new ImporterContactsLinkedInCommand(ExportLinkedIn), CancellationToken.None);

        Assert.Equal(3, bilan.NombreImportes);
        Assert.Equal(1, bilan.NombreIgnores);
        Assert.DoesNotContain(_contacts.Contacts, c => c.Prenom == "Ancien");
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_l_export_linkedin_est_refuse()
    {
        await Assert.ThrowsAsync<ValidationApplicationException>(() => new ImporterContactsLinkedInCommandHandler(_contacts, _unitOfWork)
            .Handle(new ImporterContactsLinkedInCommand("a,b,c\n1,2,3"), CancellationToken.None));
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Les_relations_sont_retrouvees_par_entreprise()
    {
        await new ImporterContactsLinkedInCommandHandler(_contacts, _unitOfWork)
            .Handle(new ImporterContactsLinkedInCommand(ExportLinkedIn), CancellationToken.None);

        var resultat = await new ContactsDansEntreprisesQueryHandler(_contacts)
            .Handle(new ContactsDansEntreprisesQuery(["CGI", "Desjardins", "Mirego"]), CancellationToken.None);

        Assert.Equal(["CGI", "Desjardins"], resultat.Select(r => r.Nom));
        Assert.Equal("Julie Roy", Assert.Single(resultat[0].Contacts).NomComplet);
        Assert.Equal(["Marc Tremblay", "Sophie"], resultat[1].Contacts.Select(c => c.NomComplet));
    }

    [Fact]
    public async Task Un_fichier_sans_relation_valide_est_refuse_et_garde_l_import_precedent()
    {
        _contacts.Contacts.Add(ContactLinkedIn.Creer("Ancien", "Contact", "X", null, null, null));
        const string SansNom = """
            First Name,Last Name,URL,Email Address,Company,Position,Connected On
            ,,,,Anonyme,,
            """;

        await Assert.ThrowsAsync<ValidationApplicationException>(() => new ImporterContactsLinkedInCommandHandler(_contacts, _unitOfWork)
            .Handle(new ImporterContactsLinkedInCommand(SansNom), CancellationToken.None));

        Assert.Contains(_contacts.Contacts, c => c.Prenom == "Ancien");
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public void Le_lecteur_gere_les_fins_de_ligne_windows_le_bom_et_un_retour_a_la_ligne_entre_guillemets()
    {
        var contenu = "\uFEFFFirst Name,Last Name,URL,Email Address,Company,Position,Connected On\r\n"
            + "Julie,Roy,,,CGI,\"Recruteuse\r\nTI\",\r\n"
            + "Marc,O\"Neil,,,Desjardins,Analyste,\r\n";

        var lignes = LecteurConnectionsLinkedIn.Lire(contenu)!;

        Assert.Equal(2, lignes.Count);
        Assert.Equal("Recruteuse\r\nTI", lignes[0].Poste);
        Assert.Equal("CGI", lignes[0].Entreprise);
        Assert.Equal("O\"Neil", lignes[1].Nom);
        Assert.Equal("Analyste", lignes[1].Poste);
    }

    [Fact]
    public async Task Un_nom_d_entreprise_generique_d_un_seul_mot_ne_correspond_pas_a_tout()
    {
        _contacts.Contacts.Add(ContactLinkedIn.Creer("Paul", "Generique", "Canada", null, null, null));
        _contacts.Contacts.Add(ContactLinkedIn.Creer("Lea", "Cgi", "Groupe CGI", null, null, null));
        _contacts.Contacts.Add(ContactLinkedIn.Creer("Ali", "Banque", "Banque Nationale", null, null, null));

        var resultat = await new ContactsDansEntreprisesQueryHandler(_contacts)
            .Handle(new ContactsDansEntreprisesQuery(["Banque Nationale du Canada", "CGI"]), CancellationToken.None);

        Assert.Equal(["Banque Nationale du Canada", "CGI"], resultat.Select(r => r.Nom));
        Assert.Equal("Ali Banque", Assert.Single(resultat[0].Contacts).NomComplet);
        var lea = Assert.Single(resultat[1].Contacts);
        Assert.Equal("Lea Cgi", lea.NomComplet);
        Assert.Equal("Groupe CGI", lea.Entreprise);
    }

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
