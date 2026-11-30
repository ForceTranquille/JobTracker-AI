using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests;

public class OffreSuggereeTests
{
    private static readonly DateTime CollecteeLe = new(2026, 11, 29, 12, 30, 0, DateTimeKind.Utc);

    private static OffreSuggeree CreerSuggestion() =>
        OffreSuggeree.Creer(
            "Adzuna",
            "4321",
            "Développeur .NET",
            "Contoso",
            "https://www.adzuna.ca/land/ad/4321",
            "Développement d'API ASP.NET Core.",
            CollecteeLe,
            lieu: "Laval, Québec",
            datePublication: new DateOnly(2026, 11, 28),
            salaire: Salaire.Creer(80000m, 95000m));

    [Fact]
    public void Creer_DonneesValides_StatutNouvelleEtChampsNettoyes()
    {
        var suggestion = OffreSuggeree.Creer(
            "  Adzuna ",
            " 4321 ",
            " Développeur .NET ",
            " Contoso ",
            "https://www.adzuna.ca/land/ad/4321",
            null,
            CollecteeLe,
            lieu: "   ");

        Assert.Equal(StatutSuggestion.Nouvelle, suggestion.Statut);
        Assert.Equal("Adzuna", suggestion.Source);
        Assert.Equal("4321", suggestion.IdExterne);
        Assert.Equal("Développeur .NET", suggestion.Titre);
        Assert.Equal("Contoso", suggestion.NomEntreprise);
        Assert.Equal(string.Empty, suggestion.Extrait);
        Assert.Null(suggestion.Lieu);
        Assert.Null(suggestion.Score);
        Assert.Null(suggestion.CandidatureId);
        Assert.Empty(suggestion.Competences);
        Assert.Equal(CollecteeLe, suggestion.CollecteeLeUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas une url")]
    [InlineData("ftp://exemple.com/offre")]
    public void Creer_UrlAbsenteOuInvalide_LanceDomainException(string url)
    {
        Assert.Throws<DomainException>(() => OffreSuggeree.Creer(
            "Adzuna", "1", "Développeur", "Contoso", url, "Extrait", CollecteeLe));
    }

    [Fact]
    public void Creer_ExtraitTropLong_LanceDomainException()
    {
        var extrait = new string('x', OffreSuggeree.LongueurMaxExtrait + 1);

        Assert.Throws<DomainException>(() => OffreSuggeree.Creer(
            "Adzuna", "1", "Développeur", "Contoso", "https://exemple.com/1", extrait, CollecteeLe));
    }

    [Fact]
    public void Creer_SourceVide_LanceDomainException()
    {
        Assert.Throws<DomainException>(() => OffreSuggeree.Creer(
            " ", "1", "Développeur", "Contoso", "https://exemple.com/1", "Extrait", CollecteeLe));
    }

    [Fact]
    public void DefinirCompetences_RemplaceLaListeEtIgnoreLesDoublons()
    {
        var suggestion = CreerSuggestion();
        suggestion.DefinirCompetences([CompetenceRequise.Creer("Java")]);

        suggestion.DefinirCompetences(
        [
            CompetenceRequise.Creer("C#", ImportanceCompetence.Obligatoire, 3),
            CompetenceRequise.Creer("c#", ImportanceCompetence.Souhaitee),
            CompetenceRequise.Creer("Angular", ImportanceCompetence.Souhaitee),
        ]);

        Assert.Equal(new[] { "C#", "Angular" }, suggestion.Competences.Select(c => c.Nom));
        Assert.Equal(3, suggestion.Competences.First().AnneesMinimum);
    }

    [Fact]
    public void EnregistrerScore_ConserveLeScore()
    {
        var suggestion = CreerSuggestion();
        var score = ScoreCorrespondance.Creer(72, ["C# (obligatoire)"], ["Docker (souhaitée)"], CollecteeLe);

        suggestion.EnregistrerScore(score);

        Assert.Equal(score, suggestion.Score);
    }

    [Fact]
    public void Ignorer_PuisRestaurer_RevientANouvelle()
    {
        var suggestion = CreerSuggestion();

        suggestion.Ignorer();
        Assert.Equal(StatutSuggestion.Ignoree, suggestion.Statut);

        suggestion.Ignorer();
        Assert.Equal(StatutSuggestion.Ignoree, suggestion.Statut);

        suggestion.Restaurer();
        Assert.Equal(StatutSuggestion.Nouvelle, suggestion.Statut);

        suggestion.Restaurer();
        Assert.Equal(StatutSuggestion.Nouvelle, suggestion.Statut);
    }

    [Fact]
    public void MarquerAjoutee_DepuisNouvelleOuIgnoree_FixeLaCandidature()
    {
        var nouvelle = CreerSuggestion();
        var ignoree = CreerSuggestion();
        ignoree.Ignorer();
        var candidatureId = Guid.NewGuid();

        nouvelle.MarquerAjoutee(candidatureId);
        ignoree.MarquerAjoutee(candidatureId);

        Assert.Equal(StatutSuggestion.Ajoutee, nouvelle.Statut);
        Assert.Equal(candidatureId, nouvelle.CandidatureId);
        Assert.Equal(StatutSuggestion.Ajoutee, ignoree.Statut);
    }

    [Fact]
    public void MarquerAjoutee_IdentifiantVide_LanceDomainException()
    {
        var suggestion = CreerSuggestion();

        Assert.Throws<DomainException>(() => suggestion.MarquerAjoutee(Guid.Empty));
        Assert.Equal(StatutSuggestion.Nouvelle, suggestion.Statut);
    }

    [Fact]
    public void Ajoutee_EstUnEtatFinal()
    {
        var suggestion = CreerSuggestion();
        suggestion.MarquerAjoutee(Guid.NewGuid());

        Assert.Throws<DomainException>(() => suggestion.MarquerAjoutee(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => suggestion.Ignorer());
        Assert.Throws<DomainException>(() => suggestion.Restaurer());
        Assert.Equal(StatutSuggestion.Ajoutee, suggestion.Statut);
    }
}
