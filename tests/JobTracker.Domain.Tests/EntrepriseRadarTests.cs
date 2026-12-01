using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Domain.Tests;

public class EntrepriseRadarTests
{
    private static readonly DateTime Lundi = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

    private const string Criteres = "ca|montréal|21232|";

    [Fact]
    public void Creer_met_l_entreprise_au_statut_a_contacter()
    {
        var entreprise = EntrepriseRadar.Creer("  Desjardins ", "Lévis", "Finance");

        Assert.Equal("Desjardins", entreprise.Nom);
        Assert.Equal("Lévis", entreprise.Ville);
        Assert.Equal(StatutRadar.AContacter, entreprise.Statut);
        Assert.Null(entreprise.OffresActives);
        Assert.Null(entreprise.Tendance);
    }

    [Theory]
    [InlineData("")]
    [InlineData("...")]
    public void Creer_refuse_un_nom_vide_ou_sans_lettre(string nom)
    {
        Assert.Throws<DomainException>(() => EntrepriseRadar.Creer(nom));
    }

    [Fact]
    public void Correspond_reconnait_le_meme_employeur_ecrit_autrement()
    {
        var entreprise = EntrepriseRadar.Creer("CGI");

        Assert.True(entreprise.Correspond("CGI inc."));
        Assert.False(entreprise.Correspond("CGIS Logistique"));
    }

    [Fact]
    public void EnregistrerOffresActives_calcule_la_tendance_depuis_le_dernier_changement()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        entreprise.EnregistrerOffresActives(4, Criteres, Lundi);
        Assert.Null(entreprise.Tendance);

        entreprise.EnregistrerOffresActives(7, Criteres, Lundi.AddDays(1));
        Assert.Equal(3, entreprise.Tendance);

        // Même nombre : la tendance reste celle du dernier changement, seule la date bouge.
        entreprise.EnregistrerOffresActives(7, Criteres, Lundi.AddDays(2));
        Assert.Equal(3, entreprise.Tendance);
        Assert.Equal(Lundi.AddDays(2), entreprise.OffresVuesLeUtc);

        entreprise.EnregistrerOffresActives(5, Criteres, Lundi.AddDays(3));
        Assert.Equal(-2, entreprise.Tendance);
    }

    [Fact]
    public void D_autres_criteres_de_recherche_repartent_sans_tendance()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");
        entreprise.EnregistrerOffresActives(4, Criteres, Lundi);
        entreprise.EnregistrerOffresActives(6, Criteres, Lundi.AddDays(1));
        Assert.Equal(2, entreprise.Tendance);

        // Une recherche à Joliette n'est pas comparable à une recherche à Montréal.
        entreprise.EnregistrerOffresActives(1, "ca|joliette||", Lundi.AddDays(2));

        Assert.Equal(1, entreprise.OffresActives);
        Assert.Null(entreprise.Tendance);
        Assert.Equal("ca|joliette||", entreprise.CriteresObservation);
    }

    [Fact]
    public void EnregistrerOffresActives_refuse_un_nombre_negatif()
    {
        Assert.Throws<DomainException>(() => EntrepriseRadar.Creer("A").EnregistrerOffresActives(-1, Criteres, Lundi));
    }

    [Fact]
    public void MettreAJourFiche_enregistre_le_contact_et_efface_les_champs_vides()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins", "Lévis", "Finance");

        entreprise.MettreAJourFiche(
            "  ", "Finance", "https://www.desjardins.com/carrieres", "Marie Tremblay", "Recruteuse TI",
            "marie.tremblay@exemple.com", "https://www.linkedin.com/in/marie", "Appelée le 30 novembre.");

        Assert.Null(entreprise.Ville);
        Assert.Equal("Marie Tremblay", entreprise.ContactNom);
        Assert.Equal("marie.tremblay@exemple.com", entreprise.ContactCourriel);
        Assert.NotNull(entreprise.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("pas-un-courriel", null)]
    [InlineData("a@b", null)]
    [InlineData(null, "javascript:alert(1)")]
    public void MettreAJourFiche_refuse_un_courriel_ou_une_adresse_invalide(string? courriel, string? linkedIn)
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        Assert.Throws<DomainException>(
            () => entreprise.MettreAJourFiche(null, null, null, null, null, courriel, linkedIn, null));
    }

    [Fact]
    public void ChangerStatut_refuse_une_valeur_inconnue()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        entreprise.ChangerStatut(StatutRadar.CandidatureEnvoyee, Lundi);
        Assert.Equal(StatutRadar.CandidatureEnvoyee, entreprise.Statut);
        Assert.Throws<DomainException>(() => entreprise.ChangerStatut((StatutRadar)99, Lundi));
    }

    [Fact]
    public void Un_changement_de_statut_est_ajoute_a_la_chronologie()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        entreprise.ChangerStatut(StatutRadar.Contactee, Lundi);
        entreprise.ChangerStatut(StatutRadar.Contactee, Lundi.AddDays(1));

        var evenement = Assert.Single(entreprise.Evenements);
        Assert.Equal("À contacter → Contactée", evenement.Description);
        Assert.Equal(EtapeRadar.ChangementStatut, evenement.Etape);
        Assert.True(evenement.Automatique);
        Assert.Equal(entreprise.Id, evenement.EntrepriseRadarId);
    }

    [Fact]
    public void NoterDemarche_ajoute_une_note_dont_le_texte_est_obligatoire()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        var evenement = entreprise.NoterDemarche(EtapeRadar.Note, "  Vu son stand au salon ", Lundi, Lundi);

        Assert.Equal("Vu son stand au salon", evenement.Description);
        Assert.Equal(EtapeRadar.Note, evenement.Etape);
        Assert.False(evenement.Automatique);
        Assert.Throws<DomainException>(() => entreprise.NoterDemarche(EtapeRadar.Note, " ", Lundi, Lundi));
        Assert.Throws<DomainException>(() => entreprise.NoterDemarche(EtapeRadar.Note, new string('x', EvenementRadar.LongueurMaxDescription + 1), Lundi, Lundi));
    }

    [Fact]
    public void Une_etape_typee_se_passe_de_detail_et_peut_etre_datee_dans_le_passe()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        var evenement = entreprise.NoterDemarche(EtapeRadar.CvEnvoye, null, Lundi.AddDays(-3), Lundi);

        Assert.Null(evenement.Description);
        Assert.Equal(Lundi.AddDays(-3), evenement.SurvenuLeUtc);
        Assert.Throws<DomainException>(() => entreprise.NoterDemarche(EtapeRadar.Appel, null, Lundi.AddDays(1), Lundi));
        Assert.Throws<DomainException>(() => entreprise.NoterDemarche(EtapeRadar.ChangementStatut, "x", Lundi, Lundi));
    }

    [Theory]
    [InlineData(EtapeRadar.CvEnvoye, StatutRadar.AContacter, StatutRadar.CandidatureEnvoyee)]
    [InlineData(EtapeRadar.Appel, StatutRadar.AContacter, StatutRadar.Contactee)]
    [InlineData(EtapeRadar.Entretien, StatutRadar.CandidatureEnvoyee, StatutRadar.EnDiscussion)]
    [InlineData(EtapeRadar.CourrielEnvoye, StatutRadar.EnDiscussion, StatutRadar.EnDiscussion)]
    [InlineData(EtapeRadar.Entretien, StatutRadar.PasPourMoi, StatutRadar.PasPourMoi)]
    [InlineData(EtapeRadar.Relance, StatutRadar.AContacter, StatutRadar.AContacter)]
    public void Une_etape_fait_avancer_le_statut_sans_jamais_reculer(EtapeRadar etape, StatutRadar avant, StatutRadar apres)
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");
        entreprise.ChangerStatut(avant, Lundi.AddDays(-10));
        var evenementsAvant = entreprise.Evenements.Count;

        entreprise.NoterDemarche(etape, null, Lundi, Lundi);

        Assert.Equal(apres, entreprise.Statut);
        Assert.Equal(evenementsAvant + (avant == apres ? 1 : 2), entreprise.Evenements.Count);
    }

    [Fact]
    public void Le_changement_de_statut_suit_la_date_de_l_etape_sans_passer_avant_le_precedent()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");
        entreprise.NoterDemarche(EtapeRadar.Appel, null, Lundi.AddDays(-10), Lundi);
        Assert.Equal(Lundi.AddDays(-10), entreprise.Evenements.Single(e => e.Automatique).SurvenuLeUtc);

        entreprise.ChangerStatut(StatutRadar.Contactee, Lundi.AddDays(-2));
        entreprise.NoterDemarche(EtapeRadar.CvEnvoye, null, Lundi.AddDays(-5), Lundi);

        var dernier = entreprise.Evenements.Where(e => e.Automatique).MaxBy(e => e.SurvenuLeUtc)!;
        Assert.Equal("Contactée → Candidature envoyée", dernier.Description);
        Assert.True(dernier.SurvenuLeUtc >= Lundi.AddDays(-10));
    }

    [Fact]
    public void Une_etape_notee_se_retire_mais_pas_un_changement_de_statut()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");
        var cv = entreprise.NoterDemarche(EtapeRadar.CvEnvoye, null, Lundi, Lundi);
        var statut = entreprise.Evenements.Single(e => e.Automatique);

        Assert.True(entreprise.RetirerDemarche(cv.Id));
        Assert.False(entreprise.RetirerDemarche(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => entreprise.RetirerDemarche(statut.Id));
        Assert.Equal(StatutRadar.CandidatureEnvoyee, entreprise.Statut);
    }

    [Fact]
    public void La_prochaine_etape_se_prevoit_et_s_efface()
    {
        var entreprise = EntrepriseRadar.Creer("Desjardins");

        entreprise.PrevoirProchaineEtape("  Relancer Julie ", new DateOnly(2026, 12, 8));
        Assert.Equal("Relancer Julie", entreprise.ProchaineAction);
        Assert.Equal(new DateOnly(2026, 12, 8), entreprise.ProchaineActionLe);

        entreprise.PrevoirProchaineEtape(" ", null);
        Assert.Null(entreprise.ProchaineAction);
        Assert.Null(entreprise.ProchaineActionLe);
        Assert.Throws<DomainException>(() => entreprise.PrevoirProchaineEtape(null, new DateOnly(2026, 12, 8)));
    }

    [Fact]
    public void Un_contact_linkedin_garde_un_profil_valide_et_tronque_les_textes_trop_longs()
    {
        var contact = ContactLinkedIn.Creer(" Julie ", "Roy", new string('a', 300), "Recruteuse TI", "javascript:alert(1)", null);

        Assert.Equal("Julie Roy", contact.NomComplet);
        Assert.Equal(ContactLinkedIn.LongueurMaxTexte, contact.Entreprise!.Length);
        Assert.Null(contact.Url);
        Assert.Equal("https://www.linkedin.com/in/julie", ContactLinkedIn.Creer("Julie", null, null, null, "https://www.linkedin.com/in/julie", null).Url);
        Assert.Equal("Roy", ContactLinkedIn.Creer(null, "Roy", null, null, null, null).NomComplet);
        Assert.Throws<DomainException>(() => ContactLinkedIn.Creer(" ", null, "CGI", null, null, null));
    }

    [Fact]
    public void Les_codes_cnp_sont_uniques_et_ont_des_intitules()
    {
        Assert.Equal(CodesCnp.Tous.Count, CodesCnp.Tous.Select(c => c.Code).Distinct().Count());
        Assert.All(CodesCnp.Tous, c => Assert.NotEmpty(c.MotsCles));
        Assert.All(CodesCnp.Tous, c => Assert.Equal(3, c.MotsClesAnglais.Count));
        Assert.Equal("Développeurs et programmeurs de logiciels", CodesCnp.Trouver(" 21232 ")?.Titre);
        Assert.Null(CodesCnp.Trouver("99999"));
    }
}
