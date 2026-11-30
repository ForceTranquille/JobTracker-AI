using JobTracker.Application.Features.OffresSuggerees.IgnorerOffreSuggeree;
using JobTracker.Application.Features.OffresSuggerees.ListerOffresSuggerees;
using JobTracker.Application.Features.OffresSuggerees.RestaurerOffreSuggeree;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.OffresSuggerees;

public class ListerOffresSuggereesQueryHandlerTests
{
    private static readonly DateTime CollecteeLe = new(2026, 11, 29, 12, 30, 0, DateTimeKind.Utc);

    private readonly FakeOffreSuggereeRepository _suggestions = new();
    private readonly FakeEntrepriseSuivieRepository _entreprisesSuivies = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private OffreSuggeree Ajouter(string id, int? score, DateOnly? publication)
    {
        var suggestion = OffreSuggeree.Creer(
            "Adzuna", id, $"Offre {id}", "Contoso", $"https://exemple.com/{id}", "", CollecteeLe,
            datePublication: publication);
        if (score is { } valeur)
        {
            suggestion.EnregistrerScore(ScoreCorrespondance.Creer(valeur, [], [], CollecteeLe));
        }

        _suggestions.Offres.Add(suggestion);
        return suggestion;
    }

    [Fact]
    public async Task Handle_TrieParScoreDecroissantPuisParDateDecroissante()
    {
        Ajouter("sans-score", null, new DateOnly(2026, 11, 29));
        Ajouter("moyen-ancien", 60, new DateOnly(2026, 11, 20));
        Ajouter("eleve", 85, new DateOnly(2026, 11, 1));
        Ajouter("moyen-recent", 60, new DateOnly(2026, 11, 28));

        var liste = await new ListerOffresSuggereesQueryHandler(_suggestions, _entreprisesSuivies)
            .Handle(new ListerOffresSuggereesQuery(), CancellationToken.None);

        Assert.Equal(
            new[] { "eleve", "moyen-recent", "moyen-ancien", "sans-score" },
            liste.Select(o => o.IdExterne));
    }

    [Fact]
    public async Task Handle_FiltreParStatutEtScoreMinimal()
    {
        Ajouter("faible", 30, null);
        Ajouter("eleve", 80, null);
        Ajouter("sans-score", null, null);
        Ajouter("ignoree", 90, null).Ignorer();

        var handler = new ListerOffresSuggereesQueryHandler(_suggestions, _entreprisesSuivies);
        var nouvelles = await handler.Handle(new ListerOffresSuggereesQuery(ScoreMin: 50), CancellationToken.None);
        var ignorees = await handler.Handle(
            new ListerOffresSuggereesQuery(StatutSuggestion.Ignoree),
            CancellationToken.None);
        var toutes = await handler.Handle(new ListerOffresSuggereesQuery(Statut: null), CancellationToken.None);

        Assert.Equal(new[] { "eleve" }, nouvelles.Select(o => o.IdExterne));
        Assert.Equal(new[] { "ignoree" }, ignorees.Select(o => o.IdExterne));
        Assert.Equal(4, toutes.Count);
    }

    [Fact]
    public async Task IgnorerPuisRestaurer_ChangeLeStatutEtSauvegarde()
    {
        var suggestion = Ajouter("1", 70, null);

        await new IgnorerOffreSuggereeCommandHandler(_suggestions, _unitOfWork)
            .Handle(new IgnorerOffreSuggereeCommand(suggestion.Id), CancellationToken.None);
        Assert.Equal(StatutSuggestion.Ignoree, suggestion.Statut);

        await new RestaurerOffreSuggereeCommandHandler(_suggestions, _unitOfWork)
            .Handle(new RestaurerOffreSuggereeCommand(suggestion.Id), CancellationToken.None);
        Assert.Equal(StatutSuggestion.Nouvelle, suggestion.Statut);
        Assert.Equal(2, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public void Validateur_ScoreMinimalHorsBornes_EstRefuse()
    {
        var validateur = new ListerOffresSuggereesQueryValidator();

        Assert.False(validateur.Validate(new ListerOffresSuggereesQuery(ScoreMin: 101)).IsValid);
        Assert.False(validateur.Validate(new ListerOffresSuggereesQuery(ScoreMin: -1)).IsValid);
        Assert.True(validateur.Validate(new ListerOffresSuggereesQuery(ScoreMin: 75)).IsValid);
        Assert.True(validateur.Validate(new ListerOffresSuggereesQuery(Statut: null)).IsValid);
    }

    [Fact]
    public async Task Handle_signale_les_offres_des_entreprises_suivies()
    {
        _entreprisesSuivies.Entreprises.Add(EntrepriseSuivie.Creer("Contoso inc."));
        Ajouter("suivie", 70, null);

        var offre = Assert.Single(await new ListerOffresSuggereesQueryHandler(_suggestions, _entreprisesSuivies)
            .Handle(new ListerOffresSuggereesQuery(), CancellationToken.None));

        Assert.True(offre.EntrepriseSuivie);
    }
}
