using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.OffresSuggerees.AjouterOffreSuggeree;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.OffresSuggerees;

public class AjouterOffreSuggereeCommandHandlerTests
{
    private static readonly DateTime CollecteeLe = new(2026, 11, 29, 12, 30, 0, DateTimeKind.Utc);

    private readonly FakeOffreSuggereeRepository _suggestions = new();
    private readonly FakeEntrepriseRepository _entreprises = new();
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeProfilRepository _profils = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private AjouterOffreSuggereeCommandHandler CreerHandler() => new(
        _suggestions,
        _entreprises,
        _offres,
        _candidatures,
        _profils,
        _unitOfWork,
        new FakeTimeProvider(new DateOnly(2026, 11, 29)));

    private OffreSuggeree AjouterSuggestion(string nomEntreprise = "Contoso", bool avecScore = true)
    {
        var suggestion = OffreSuggeree.Creer(
            "Adzuna",
            "4321",
            "Développeur .NET",
            nomEntreprise,
            "https://www.adzuna.ca/land/ad/4321",
            "Développement d'API ASP.NET Core.",
            CollecteeLe,
            lieu: "Laval, Québec",
            datePublication: new DateOnly(2026, 11, 28),
            salaire: Salaire.Creer(80000m, 95000m));
        suggestion.DefinirCompetences(
        [
            CompetenceRequise.Creer("C#", ImportanceCompetence.Obligatoire, 3),
            CompetenceRequise.Creer("Angular", ImportanceCompetence.Souhaitee),
        ]);
        if (avecScore)
        {
            suggestion.EnregistrerScore(ScoreCorrespondance.Creer(72, ["C# (obligatoire)"], ["Angular (souhaitée)"], CollecteeLe));
        }

        _suggestions.Offres.Add(suggestion);
        return suggestion;
    }

    [Fact]
    public async Task Handle_CreeEntrepriseOffreEtCandidatureEnUneSauvegarde()
    {
        var suggestion = AjouterSuggestion();

        var resultat = await CreerHandler().Handle(new AjouterOffreSuggereeCommand(suggestion.Id), CancellationToken.None);

        var entreprise = Assert.Single(_entreprises.Entreprises);
        Assert.Equal("Contoso", entreprise.Nom);

        var offre = Assert.Single(_offres.Offres);
        Assert.Equal(resultat.OffreEmploiId, offre.Id);
        Assert.Equal(entreprise.Id, offre.EntrepriseId);
        Assert.Equal("Développeur .NET", offre.Titre);
        Assert.Equal(
            "Développement d'API ASP.NET Core.\n\nSource : Adzuna — https://www.adzuna.ca/land/ad/4321",
            offre.Description);
        Assert.Equal("https://www.adzuna.ca/land/ad/4321", offre.Url);
        Assert.Equal("Laval, Québec", offre.Localisation);
        Assert.Equal(TypeEmploi.TempsPlein, offre.TypeEmploi);
        Assert.Equal(ModeTravail.Presentiel, offre.ModeTravail);
        Assert.Equal(new DateOnly(2026, 11, 28), offre.DatePublication);
        Assert.Equal(Salaire.Creer(80000m, 95000m), offre.Salaire);
        Assert.NotSame(suggestion.Salaire, offre.Salaire);
        Assert.Equal(new[] { "C#", "Angular" }, offre.Competences.Select(c => c.Nom));
        Assert.Equal(3, offre.Competences.First().AnneesMinimum);

        var candidature = Assert.Single(_candidatures.Candidatures);
        Assert.Equal(resultat.CandidatureId, candidature.Id);
        Assert.Equal(offre.Id, candidature.OffreEmploiId);
        Assert.Equal(StatutCandidature.Brouillon, candidature.Statut);
        Assert.Equal("Ajoutée depuis les offres suggérées (Adzuna).", candidature.Notes);
        Assert.NotNull(candidature.Score);
        Assert.Equal(72, candidature.Score.Valeur);
        Assert.NotSame(suggestion.Score, candidature.Score);

        Assert.Equal(StatutSuggestion.Ajoutee, suggestion.Statut);
        Assert.Equal(candidature.Id, suggestion.CandidatureId);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_EntrepriseExistante_EstReutiliseeSansTenirCompteDeLaCasse()
    {
        var existante = Entreprise.Creer("Contoso");
        _entreprises.Entreprises.Add(existante);
        var suggestion = AjouterSuggestion("  CONTOSO ");

        await CreerHandler().Handle(new AjouterOffreSuggereeCommand(suggestion.Id), CancellationToken.None);

        Assert.Single(_entreprises.Entreprises);
        Assert.Equal(existante.Id, Assert.Single(_offres.Offres).EntrepriseId);
    }

    [Fact]
    public async Task Handle_SansScore_CalculeLeScoreAvecLeProfil()
    {
        var profil = Profil.Creer("Jean Tremblay", "Développeur .NET", "CV", 5);
        profil.AjouterCompetence(Competence.Creer("C#", 5));
        _profils.Profil = profil;
        var suggestion = AjouterSuggestion(avecScore: false);

        await CreerHandler().Handle(new AjouterOffreSuggereeCommand(suggestion.Id), CancellationToken.None);

        var candidature = Assert.Single(_candidatures.Candidatures);
        Assert.NotNull(candidature.Score);
        Assert.Contains("C# (obligatoire)", candidature.Score.PointsForts);
    }

    [Fact]
    public async Task Handle_DejaAjoutee_LanceDomainExceptionSansRienCreer()
    {
        var suggestion = AjouterSuggestion();
        suggestion.MarquerAjoutee(Guid.NewGuid());

        await Assert.ThrowsAsync<DomainException>(
            () => CreerHandler().Handle(new AjouterOffreSuggereeCommand(suggestion.Id), CancellationToken.None));

        Assert.Empty(_entreprises.Entreprises);
        Assert.Empty(_offres.Offres);
        Assert.Empty(_candidatures.Candidatures);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_SuggestionInconnue_LanceNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreerHandler().Handle(new AjouterOffreSuggereeCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public void ConstruireDescription_SansExtrait_ContientSeulementLaSource()
    {
        var suggestion = OffreSuggeree.Creer(
            "Exemple", "1", "Développeur", "Contoso", "https://example.com/offres/1", "  ", CollecteeLe);

        Assert.Equal(
            "Source : Exemple — https://example.com/offres/1",
            AjouterOffreSuggereeCommandHandler.ConstruireDescription(suggestion));
    }
}
