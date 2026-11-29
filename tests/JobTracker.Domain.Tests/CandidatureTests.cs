using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests;

public class CandidatureTests
{
    private static readonly DateOnly Aujourdhui = new(2026, 11, 28);

    private static Candidature CreerCandidature() => Candidature.Creer(Guid.NewGuid());

    private static Candidature CreerCandidaturePostulee()
    {
        var candidature = CreerCandidature();
        candidature.ChangerStatut(StatutCandidature.Postulee, Aujourdhui);
        return candidature;
    }

    /// <summary>Amène une candidature au statut voulu en passant par des transitions valides.</summary>
    private static Candidature CreerCandidatureAuStatut(StatutCandidature statut)
    {
        var candidature = CreerCandidature();
        var chemin = statut switch
        {
            StatutCandidature.Brouillon => Array.Empty<StatutCandidature>(),
            StatutCandidature.Postulee => new[] { StatutCandidature.Postulee },
            StatutCandidature.Entrevue => new[] { StatutCandidature.Postulee, StatutCandidature.Entrevue },
            StatutCandidature.Offre => new[] { StatutCandidature.Postulee, StatutCandidature.Offre },
            StatutCandidature.Acceptee =>
                new[] { StatutCandidature.Postulee, StatutCandidature.Offre, StatutCandidature.Acceptee },
            StatutCandidature.Refusee => new[] { StatutCandidature.Postulee, StatutCandidature.Refusee },
            StatutCandidature.Abandonnee => new[] { StatutCandidature.Abandonnee },
            _ => throw new ArgumentOutOfRangeException(nameof(statut)),
        };

        foreach (var etape in chemin)
        {
            candidature.ChangerStatut(etape, Aujourdhui);
        }

        return candidature;
    }

    [Fact]
    public void Creer_NouvelleCandidature_EstBrouillonAvecUnEvenement()
    {
        var candidature = CreerCandidature();

        Assert.Equal(StatutCandidature.Brouillon, candidature.Statut);
        var evenement = Assert.Single(candidature.Historique);
        Assert.Null(evenement.AncienStatut);
        Assert.Equal(StatutCandidature.Brouillon, evenement.NouveauStatut);
        Assert.Equal(candidature.Id, evenement.CandidatureId);
        Assert.Null(candidature.DateCandidature);
        Assert.False(candidature.EstTerminee);
    }

    [Fact]
    public void Creer_OffreEmploiIdVide_LanceDomainException()
    {
        Assert.Throws<DomainException>(() => Candidature.Creer(Guid.Empty));
    }

    [Fact]
    public void ChangerStatut_BrouillonVersPostulee_FixeDateCandidatureEtAjouteHistorique()
    {
        var candidature = CreerCandidature();

        candidature.ChangerStatut(StatutCandidature.Postulee, Aujourdhui, "Envoyée par courriel");

        Assert.Equal(StatutCandidature.Postulee, candidature.Statut);
        Assert.Equal(Aujourdhui, candidature.DateCandidature);
        Assert.Equal(2, candidature.Historique.Count);
        var dernier = candidature.Historique.Last();
        Assert.Equal(StatutCandidature.Brouillon, dernier.AncienStatut);
        Assert.Equal(StatutCandidature.Postulee, dernier.NouveauStatut);
        Assert.Equal("Envoyée par courriel", dernier.Commentaire);
        Assert.NotNull(candidature.UpdatedAtUtc);
    }

    [Fact]
    public void ChangerStatut_EntrevueVersEntrevue_EstAutorise()
    {
        var candidature = CreerCandidatureAuStatut(StatutCandidature.Entrevue);

        candidature.ChangerStatut(StatutCandidature.Entrevue, Aujourdhui, "Deuxième entrevue");

        Assert.Equal(StatutCandidature.Entrevue, candidature.Statut);
        Assert.Equal(4, candidature.Historique.Count);
    }

    [Fact]
    public void ChangerStatut_TransitionInvalide_LanceDomainException()
    {
        var candidature = CreerCandidatureAuStatut(StatutCandidature.Refusee);

        var exception = Assert.Throws<DomainException>(
            () => candidature.ChangerStatut(StatutCandidature.Entrevue, Aujourdhui));

        Assert.Equal("Transition de statut invalide : Refusee → Entrevue.", exception.Message);
        Assert.Equal(StatutCandidature.Refusee, candidature.Statut);
    }

    [Theory]
    [InlineData(StatutCandidature.Brouillon, StatutCandidature.Entrevue)]
    [InlineData(StatutCandidature.Brouillon, StatutCandidature.Offre)]
    [InlineData(StatutCandidature.Brouillon, StatutCandidature.Brouillon)]
    [InlineData(StatutCandidature.Postulee, StatutCandidature.Brouillon)]
    [InlineData(StatutCandidature.Postulee, StatutCandidature.Acceptee)]
    [InlineData(StatutCandidature.Offre, StatutCandidature.Entrevue)]
    [InlineData(StatutCandidature.Acceptee, StatutCandidature.Refusee)]
    [InlineData(StatutCandidature.Abandonnee, StatutCandidature.Postulee)]
    public void ChangerStatut_TransitionsInvalides_LancentDomainException(
        StatutCandidature depart,
        StatutCandidature arrivee)
    {
        var candidature = CreerCandidatureAuStatut(depart);
        var nombreEvenements = candidature.Historique.Count;

        Assert.Throws<DomainException>(() => candidature.ChangerStatut(arrivee, Aujourdhui));
        Assert.Equal(depart, candidature.Statut);
        Assert.Equal(nombreEvenements, candidature.Historique.Count);
    }

    [Fact]
    public void ChangerStatut_VersStatutTerminal_AnnuleRelanceEtEstTerminee()
    {
        var candidature = CreerCandidaturePostulee();
        candidature.PlanifierRelance(Aujourdhui.AddDays(7), Aujourdhui);

        candidature.ChangerStatut(StatutCandidature.Refusee, Aujourdhui);

        Assert.Null(candidature.DateRelance);
        Assert.True(candidature.EstTerminee);
    }

    [Fact]
    public void PlanifierRelance_DateDansLeFutur_FixeDateRelance()
    {
        var candidature = CreerCandidaturePostulee();
        var date = Aujourdhui.AddDays(7);

        candidature.PlanifierRelance(date, Aujourdhui);

        Assert.Equal(date, candidature.DateRelance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PlanifierRelance_DatePasseeOuDuJour_LanceDomainException(int decalageJours)
    {
        var candidature = CreerCandidaturePostulee();

        Assert.Throws<DomainException>(
            () => candidature.PlanifierRelance(Aujourdhui.AddDays(decalageJours), Aujourdhui));
    }

    [Fact]
    public void PlanifierRelance_Brouillon_LanceDomainException()
    {
        var candidature = CreerCandidature();

        Assert.Throws<DomainException>(() => candidature.PlanifierRelance(Aujourdhui.AddDays(7), Aujourdhui));
    }

    [Fact]
    public void PlanifierRelance_CandidatureTerminee_LanceDomainException()
    {
        var candidature = CreerCandidatureAuStatut(StatutCandidature.Abandonnee);

        Assert.Throws<DomainException>(() => candidature.PlanifierRelance(Aujourdhui.AddDays(7), Aujourdhui));
    }

    [Fact]
    public void RelanceEstDue_DateAtteinte_RetourneVrai()
    {
        var candidature = CreerCandidaturePostulee();
        var date = Aujourdhui.AddDays(3);
        candidature.PlanifierRelance(date, Aujourdhui);

        Assert.True(candidature.RelanceEstDue(date));
        Assert.True(candidature.RelanceEstDue(date.AddDays(1)));
    }

    [Fact]
    public void RelanceEstDue_DateNonAtteinte_RetourneFaux()
    {
        var candidature = CreerCandidaturePostulee();
        candidature.PlanifierRelance(Aujourdhui.AddDays(3), Aujourdhui);

        Assert.False(candidature.RelanceEstDue(Aujourdhui.AddDays(2)));
    }

    [Fact]
    public void RelanceEstDue_AucuneRelance_RetourneFaux()
    {
        var candidature = CreerCandidaturePostulee();

        Assert.False(candidature.RelanceEstDue(Aujourdhui));
    }

    [Fact]
    public void AnnulerRelance_RelancePlanifiee_EffaceDateRelance()
    {
        var candidature = CreerCandidaturePostulee();
        candidature.PlanifierRelance(Aujourdhui.AddDays(3), Aujourdhui);

        candidature.AnnulerRelance();

        Assert.Null(candidature.DateRelance);
        Assert.False(candidature.RelanceEstDue(Aujourdhui.AddDays(10)));
    }

    [Fact]
    public void EnregistrerScore_ScoreValide_EstConserve()
    {
        var candidature = CreerCandidature();
        var score = ScoreCorrespondance.Creer(80, ["C#"], ["Kubernetes"], DateTime.UtcNow);

        candidature.EnregistrerScore(score);

        Assert.Equal(score, candidature.Score);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void DefinirLettreMotivation_Vide_LanceDomainException(string lettre)
    {
        var candidature = CreerCandidature();

        Assert.Throws<DomainException>(() => candidature.DefinirLettreMotivation(lettre));
    }
}
