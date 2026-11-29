using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests.Services;

public class CalculateurCorrespondanceTests
{
    private static Profil CreerProfil(int anneesExperience, params (string Nom, int Annees)[] competences)
    {
        var profil = Profil.Creer("Jean Tremblay", "Développeur Full Stack", "Texte du CV", anneesExperience);
        foreach (var (nom, annees) in competences)
        {
            profil.AjouterCompetence(Competence.Creer(nom, annees));
        }

        return profil;
    }

    private static OffreEmploi CreerOffre(params CompetenceRequise[] competences)
    {
        var offre = OffreEmploi.Creer("Développeur .NET", "Description du poste", Guid.NewGuid());
        foreach (var competence in competences)
        {
            offre.AjouterCompetence(competence);
        }

        return offre;
    }

    [Fact]
    public void Calculer_ToutesLesCompetencesPresentes_Retourne100()
    {
        var profil = CreerProfil(5, ("C#", 5), ("Angular", 3), ("Docker", 1));
        var offre = CreerOffre(
            CompetenceRequise.Creer("C Sharp"),
            CompetenceRequise.Creer("Angular 17"),
            CompetenceRequise.Creer("Docker", ImportanceCompetence.Souhaitee));

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);

        Assert.Equal(100, resultat.Valeur);
        Assert.Equal(new[] { "C Sharp (obligatoire)", "Angular 17 (obligatoire)", "Docker (souhaitée)" }, resultat.PointsForts);
        Assert.Empty(resultat.Manques);
        Assert.Empty(resultat.CompetencesManquantes);
    }

    [Fact]
    public void Calculer_AucuneCompetencePresente_ScoreFaible()
    {
        var profil = CreerProfil(5, ("Python", 5));
        var offre = CreerOffre(
            CompetenceRequise.Creer("Kubernetes"),
            CompetenceRequise.Creer("Azure", ImportanceCompetence.Souhaitee));

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);

        // Seule l'expérience (aucune exigence → part 1) compte : 0,15 / 1,00 = 15.
        Assert.Equal(15, resultat.Valeur);
        Assert.Equal(new[] { "Kubernetes (obligatoire)", "Azure (souhaitée)" }, resultat.Manques);
        Assert.Equal(new[] { "Kubernetes", "Azure" }, resultat.CompetencesManquantes);
        Assert.Empty(resultat.PointsForts);
    }

    [Fact]
    public void Calculer_SansCompetenceSouhaitee_PoidsRedistribue()
    {
        var profil = CreerProfil(5, ("C#", 5), ("SQL Server", 5));
        var offre = CreerOffre(CompetenceRequise.Creer("C#", anneesMinimum: 3), CompetenceRequise.Creer("MS SQL"));

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);

        // Sans redistribution, le maximum serait 0,60 + 0,15 = 75.
        Assert.Equal(100, resultat.Valeur);
    }

    [Fact]
    public void Calculer_ExperienceInsuffisante_BaisseLeScoreEtApparaitDansLesManques()
    {
        var profil = CreerProfil(3, ("C#", 3));
        var offre = CreerOffre(CompetenceRequise.Creer("C#", anneesMinimum: 5));

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);

        // Obligatoires : 0,5 (années insuffisantes) ; expérience : 3/5 = 0,6.
        // (0,60 × 0,5 + 0,15 × 0,6) / 0,75 = 0,52.
        Assert.Equal(52, resultat.Valeur);
        Assert.Contains("C# : 5 ans demandés, 3 ans au profil", resultat.Manques);
        Assert.Contains("Expérience : 5 ans demandés, 3 ans au profil", resultat.Manques);
        Assert.Empty(resultat.CompetencesManquantes);
    }

    [Fact]
    public void Calculer_OffreSansCompetence_Retourne0AvecMessage()
    {
        var profil = CreerProfil(5, ("C#", 5));
        var offre = CreerOffre();

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);

        Assert.Equal(0, resultat.Valeur);
        Assert.Equal(CalculateurCorrespondance.MessageOffreSansCompetence, Assert.Single(resultat.Manques));
    }

    [Fact]
    public void Calculer_ListeDeCompetences_DonneLeMemeResultatQuUneOffre()
    {
        var profil = CreerProfil(3, ("C#", 3), ("Angular", 2));
        CompetenceRequise[] competences =
        [
            CompetenceRequise.Creer("C#", anneesMinimum: 5),
            CompetenceRequise.Creer("Docker", ImportanceCompetence.Souhaitee),
        ];

        var depuisListe = CalculateurCorrespondance.Calculer(profil, competences);
        var depuisOffre = CalculateurCorrespondance.Calculer(profil, CreerOffre(competences));

        Assert.Equal(depuisOffre.Valeur, depuisListe.Valeur);
        Assert.Equal(depuisOffre.PointsForts, depuisListe.PointsForts);
        Assert.Equal(depuisOffre.Manques, depuisListe.Manques);
        Assert.Equal(new[] { "Docker" }, depuisListe.CompetencesManquantes);
    }

    [Fact]
    public void Calculer_ListeVide_Retourne0AvecMessage()
    {
        var profil = CreerProfil(5, ("C#", 5));

        var resultat = CalculateurCorrespondance.Calculer(profil, Array.Empty<CompetenceRequise>());

        Assert.Equal(0, resultat.Valeur);
        Assert.Equal(CalculateurCorrespondance.MessageOffreSansCompetence, Assert.Single(resultat.Manques));
    }
}
