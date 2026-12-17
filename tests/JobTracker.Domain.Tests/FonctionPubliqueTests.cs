using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;
using JobTracker.Domain.Services;

namespace JobTracker.Domain.Tests;

public class FonctionPubliqueTests
{
    private static readonly CorpsEmploiPublic Technicien = CorpsEmploiPublics.Trouver("technicien-informatique")!;
    private static readonly CorpsEmploiPublic Analyste = CorpsEmploiPublics.Trouver("analyste-informatique")!;

    private static OffreFonctionPublique Offre(DateOnly? fin = null, string corps = "technicien-informatique") =>
        OffreFonctionPublique.Creer("Technicien en informatique", "Revenu Québec", corps, "Montréal", "12345", null, null, fin, null, null);

    [Fact]
    public void Une_aec_rend_admissible_au_poste_de_technicien()
    {
        var resultat = EvaluateurAdmissibilite.Evaluer(Technicien, null, NiveauScolaire.Aec, false, 4);

        Assert.Equal(VerdictAdmissibilite.Admissible, resultat.Verdict);
        Assert.Contains("AEC", resultat.Raison, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_poste_qui_demande_un_bac_est_a_verifier_avec_de_l_experience_plutot_que_refuse()
    {
        var resultat = EvaluateurAdmissibilite.Evaluer(Analyste, null, NiveauScolaire.Dec, false, 4);

        Assert.Equal(VerdictAdmissibilite.AVerifier, resultat.Verdict);
        Assert.Contains("baccalauréat", resultat.Raison, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_experience_un_niveau_insuffisant_n_est_pas_admissible()
    {
        Assert.Equal(
            VerdictAdmissibilite.NonAdmissible,
            EvaluateurAdmissibilite.Evaluer(Analyste, null, NiveauScolaire.Aec, false, 0).Verdict);
    }

    [Fact]
    public void Sans_diplome_ou_avec_une_equivalence_en_attente_c_est_a_verifier()
    {
        Assert.Equal(VerdictAdmissibilite.AVerifier, EvaluateurAdmissibilite.Evaluer(Technicien, null, null, false, 3).Verdict);
        var attente = EvaluateurAdmissibilite.Evaluer(Technicien, null, null, true, 3);
        Assert.Equal(VerdictAdmissibilite.AVerifier, attente.Verdict);
        Assert.Contains("évaluation comparative", attente.Raison, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_niveau_canadien_insuffisant_reste_a_verifier_si_une_equivalence_est_en_attente()
    {
        var resultat = EvaluateurAdmissibilite.Evaluer(Analyste, null, NiveauScolaire.Aec, true, 0);

        Assert.Equal(VerdictAdmissibilite.AVerifier, resultat.Verdict);
        Assert.Contains("diplôme étranger", resultat.Raison, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_experience_exigee_plus_longue_que_celle_du_profil_est_a_verifier()
    {
        Assert.Equal(
            VerdictAdmissibilite.AVerifier,
            EvaluateurAdmissibilite.Evaluer(Technicien, 5, NiveauScolaire.Dec, false, 3).Verdict);
    }

    [Fact]
    public void Un_corps_inconnu_est_a_verifier()
    {
        var autre = CorpsEmploiPublics.Trouver(CorpsEmploiPublics.CodeAutre)!;

        Assert.Equal(VerdictAdmissibilite.AVerifier, EvaluateurAdmissibilite.Evaluer(autre, null, NiveauScolaire.Doctorat, false, 10).Verdict);
    }

    [Fact]
    public void La_priorite_favorise_l_admissibilite_puis_l_urgence()
    {
        var urgente = PrioriteOffrePublique.Calculer(VerdictAdmissibilite.Admissible, StatutOffrePublique.AEtudier, 2, false);
        var lointaine = PrioriteOffrePublique.Calculer(VerdictAdmissibilite.Admissible, StatutOffrePublique.AEtudier, 30, false);
        var aVerifier = PrioriteOffrePublique.Calculer(VerdictAdmissibilite.AVerifier, StatutOffrePublique.AEtudier, 2, false);

        Assert.Equal(100, urgente);
        Assert.True(urgente > lointaine);
        Assert.True(lointaine < aVerifier || aVerifier < urgente);
        Assert.Equal(0, PrioriteOffrePublique.Calculer(VerdictAdmissibilite.Admissible, StatutOffrePublique.AEtudier, null, true));
        Assert.Equal(0, PrioriteOffrePublique.Calculer(VerdictAdmissibilite.Admissible, StatutOffrePublique.CandidatureEnvoyee, 2, false));
    }

    [Fact]
    public void Une_offre_expire_le_lendemain_de_sa_date_limite()
    {
        var offre = Offre(new DateOnly(2027, 1, 11));

        Assert.Equal(0, offre.JoursRestants(new DateOnly(2027, 1, 11)));
        Assert.False(offre.EstExpiree(new DateOnly(2027, 1, 11)));
        Assert.True(offre.EstExpiree(new DateOnly(2027, 1, 12)));
        Assert.Null(offre.JoursRestants(new DateOnly(2027, 1, 12)));
    }

    [Fact]
    public void Une_offre_sans_date_limite_n_expire_jamais()
    {
        var offre = Offre();

        Assert.False(offre.EstExpiree(new DateOnly(2099, 1, 1)));
        Assert.Null(offre.JoursRestants(new DateOnly(2027, 1, 1)));
    }

    [Fact]
    public void Les_dates_incoherentes_et_un_corps_inconnu_sont_refuses()
    {
        Assert.Throws<DomainException>(() => OffreFonctionPublique.Creer(
            "T", "O", "technicien-informatique", null, null, null, new DateOnly(2027, 1, 11), new DateOnly(2026, 12, 7), null, null));
        Assert.Throws<DomainException>(() => Offre(corps: "pompier"));
        Assert.Throws<DomainException>(() => OffreFonctionPublique.Creer(
            "T", "O", "technicien-informatique", null, null, "javascript:alert(1)", null, null, null, null));
    }

    [Fact]
    public void Le_statut_suit_la_demarche()
    {
        var offre = Offre();

        offre.MarquerCandidatureEnvoyee(new DateOnly(2026, 12, 17));
        Assert.Equal(StatutOffrePublique.CandidatureEnvoyee, offre.Statut);
        Assert.Equal(new DateOnly(2026, 12, 17), offre.DateCandidature);

        offre.RemettreALEtude();
        Assert.Equal(StatutOffrePublique.AEtudier, offre.Statut);
        Assert.Null(offre.DateCandidature);

        offre.Ecarter();
        Assert.Equal(StatutOffrePublique.Ecartee, offre.Statut);
    }
}
