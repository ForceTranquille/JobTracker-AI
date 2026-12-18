using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.Candidatures;

public class ActualisateurScoresTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Aujourdhui = new(2026, 12, 18);

    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeProfilRepository _profils = new();

    private ActualisateurScores CreerActualisateur() =>
        new(_candidatures, _offres, _profils, new FakeTimeProvider(Maintenant));

    private static ScoreCorrespondance AncienScore() =>
        ScoreCorrespondance.Creer(10, [], ["C#"], new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

    private OffreEmploi CreerOffre(params string[] competences)
    {
        var offre = OffreEmploi.Creer("Développeur .NET", "Description", Guid.NewGuid());
        foreach (var c in competences)
        {
            offre.AjouterCompetence(CompetenceRequise.Creer(c));
        }

        _offres.Offres.Add(offre);
        return offre;
    }

    private Candidature CreerCandidature(OffreEmploi offre, bool avecScore = true)
    {
        var candidature = Candidature.Creer(offre.Id);
        if (avecScore)
        {
            candidature.EnregistrerScore(AncienScore());
        }

        _candidatures.Candidatures.Add(candidature);
        return candidature;
    }

    private void CreerProfil(params string[] competences)
    {
        var profil = Profil.Creer("Rabi Marhoum", "Développeur", "CV", 3);
        foreach (var c in competences)
        {
            profil.AjouterCompetence(Competence.Creer(c, 3));
        }

        _profils.Profil = profil;
    }

    [Fact]
    public async Task ActualiserPourOffre_RecalculeSeulementLesScoresExistantsDeCetteOffre()
    {
        CreerProfil("C#");
        var offre = CreerOffre("C#");
        var avecScore = CreerCandidature(offre);
        var sansScore = CreerCandidature(offre, avecScore: false);
        var autreOffre = CreerCandidature(CreerOffre("Java"));

        var nombre = await CreerActualisateur().ActualiserPourOffreAsync(offre, CancellationToken.None);

        Assert.Equal(1, nombre);
        Assert.Equal(100, avecScore.Score!.Valeur);
        Assert.Equal(Maintenant.UtcDateTime, avecScore.Score.CalculeLeUtc);
        Assert.Null(sansScore.Score);
        Assert.Equal(10, autreOffre.Score!.Valeur);
    }

    [Fact]
    public async Task ActualiserPourProfil_GardeLeScoreDesDemarchesTerminees()
    {
        CreerProfil("C#");
        var enCours = CreerCandidature(CreerOffre("C#"));
        var terminee = CreerCandidature(CreerOffre("C#"));
        terminee.ChangerStatut(StatutCandidature.Abandonnee, Aujourdhui);

        var nombre = await CreerActualisateur().ActualiserPourProfilAsync(_profils.Profil!, CancellationToken.None);

        Assert.Equal(1, nombre);
        Assert.Equal(100, enCours.Score!.Valeur);
        Assert.Equal(10, terminee.Score!.Valeur);
    }

    [Fact]
    public async Task ActualiserPourProfil_ScoreIdentique_NeTouchePasLaCandidature()
    {
        CreerProfil("C#");
        var candidature = CreerCandidature(CreerOffre("C#"));
        var actualisateur = CreerActualisateur();
        await actualisateur.ActualiserPourProfilAsync(_profils.Profil!, CancellationToken.None);
        var modifieeLe = candidature.UpdatedAtUtc;
        var calculeLe = candidature.Score!.CalculeLeUtc;

        var nombre = await new ActualisateurScores(
                _candidatures, _offres, _profils, new FakeTimeProvider(Maintenant.AddHours(1)))
            .ActualiserPourProfilAsync(_profils.Profil!, CancellationToken.None);

        Assert.Equal(0, nombre);
        Assert.Equal(modifieeLe, candidature.UpdatedAtUtc);
        Assert.Equal(calculeLe, candidature.Score!.CalculeLeUtc);
    }

    [Fact]
    public async Task ActualiserPourOffre_SansProfil_NeFaitRien()
    {
        var offre = CreerOffre("C#");
        var candidature = CreerCandidature(offre);

        Assert.Equal(0, await CreerActualisateur().ActualiserPourOffreAsync(offre, CancellationToken.None));
        Assert.Equal(10, candidature.Score!.Valeur);
    }
}
