using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;
using JobTracker.Infrastructure.Persistence;
using JobTracker.Infrastructure.Persistence.Repositories;

namespace JobTracker.Infrastructure.Tests.Persistence;

public sealed class CandidatureRepositoryTests : IDisposable
{
    private static readonly DateOnly _aujourdhui = new(2026, 11, 1);

    private readonly BaseDeDonneesSqlite _base = new();

    [Fact]
    public async Task Changement_de_statut_et_historique_sont_enregistres()
    {
        var offreId = await CreerOffreAsync();
        var candidature = Candidature.Creer(offreId);

        await using (var contexte = _base.CreerContexte())
        {
            await new CandidatureRepository(contexte).AjouterAsync(candidature);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        // Modification d'un agrégat chargé (suivi) dans un nouveau contexte.
        await using (var contexte = _base.CreerContexte())
        {
            var chargee = await new CandidatureRepository(contexte).ObtenirParIdAsync(candidature.Id);
            Assert.NotNull(chargee);
            Assert.Single(chargee.Historique);

            chargee.ChangerStatut(StatutCandidature.Postulee, _aujourdhui, "CV envoyé");
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relue = await new CandidatureRepository(contexte).ObtenirParIdAsync(candidature.Id);

            Assert.NotNull(relue);
            Assert.Equal(StatutCandidature.Postulee, relue.Statut);
            Assert.Equal(_aujourdhui, relue.DateCandidature);
            Assert.Equal(2, relue.Historique.Count);
            Assert.Contains(relue.Historique, e => e.AncienStatut is null && e.NouveauStatut == StatutCandidature.Brouillon);
            Assert.Contains(
                relue.Historique,
                e => e.AncienStatut == StatutCandidature.Brouillon
                    && e.NouveauStatut == StatutCandidature.Postulee
                    && e.Commentaire == "CV envoyé");
            Assert.All(relue.Historique, e => Assert.Equal(candidature.Id, e.CandidatureId));
        }
    }

    [Fact]
    public async Task Score_avec_points_forts_et_manques_est_relu_a_l_identique()
    {
        var offreId = await CreerOffreAsync();
        var candidature = Candidature.Creer(offreId);
        var calculeLe = new DateTime(2026, 11, 2, 14, 30, 0, DateTimeKind.Utc);
        candidature.EnregistrerScore(ScoreCorrespondance.Creer(82, ["C#", "Angular"], ["Kafka"], calculeLe));

        await using (var contexte = _base.CreerContexte())
        {
            await new CandidatureRepository(contexte).AjouterAsync(candidature);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relue = await new CandidatureRepository(contexte).ObtenirParIdAsync(candidature.Id);

            Assert.NotNull(relue);
            Assert.NotNull(relue.Score);
            Assert.Equal(82, relue.Score.Valeur);
            Assert.Equal(new[] { "C#", "Angular" }, relue.Score.PointsForts);
            Assert.Equal(new[] { "Kafka" }, relue.Score.Manques);
            Assert.Equal(calculeLe.Ticks, relue.Score.CalculeLeUtc.Ticks);
        }
    }

    [Fact]
    public async Task Candidature_sans_score_est_relue_avec_un_score_null()
    {
        var offreId = await CreerOffreAsync();
        var candidature = Candidature.Creer(offreId);

        await using (var contexte = _base.CreerContexte())
        {
            await new CandidatureRepository(contexte).AjouterAsync(candidature);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relue = await new CandidatureRepository(contexte).ObtenirParIdAsync(candidature.Id);

            Assert.NotNull(relue);
            Assert.Null(relue.Score);
        }
    }

    [Fact]
    public async Task ListerAvecRelanceAsync_retourne_seulement_les_relances_echues()
    {
        var offreId = await CreerOffreAsync();

        var echue = CreerCandidaturePostulee(offreId);
        echue.PlanifierRelance(new DateOnly(2026, 11, 10), _aujourdhui);

        var aLEcheance = CreerCandidaturePostulee(offreId);
        aLEcheance.PlanifierRelance(new DateOnly(2026, 11, 15), _aujourdhui);

        var future = CreerCandidaturePostulee(offreId);
        future.PlanifierRelance(new DateOnly(2026, 12, 1), _aujourdhui);

        var sansRelance = CreerCandidaturePostulee(offreId);

        await using (var contexte = _base.CreerContexte())
        {
            var depot = new CandidatureRepository(contexte);
            await depot.AjouterAsync(echue);
            await depot.AjouterAsync(aLEcheance);
            await depot.AjouterAsync(future);
            await depot.AjouterAsync(sansRelance);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var resultat = await new CandidatureRepository(contexte)
                .ListerAvecRelanceAsync(new DateOnly(2026, 11, 15));

            Assert.Equal(2, resultat.Count);
            Assert.Contains(resultat, c => c.Id == echue.Id);
            Assert.Contains(resultat, c => c.Id == aLEcheance.Id);
            Assert.DoesNotContain(resultat, c => c.Id == future.Id || c.Id == sansRelance.Id);
        }
    }

    [Fact]
    public async Task ListerAsync_filtre_par_statut()
    {
        var offreId = await CreerOffreAsync();
        var brouillon = Candidature.Creer(offreId);
        var postulee = CreerCandidaturePostulee(offreId);

        await using (var contexte = _base.CreerContexte())
        {
            var depot = new CandidatureRepository(contexte);
            await depot.AjouterAsync(brouillon);
            await depot.AjouterAsync(postulee);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var depot = new CandidatureRepository(contexte);

            var toutes = await depot.ListerAsync(null);
            var postulees = await depot.ListerAsync(StatutCandidature.Postulee);

            Assert.Equal(2, toutes.Count);
            var seule = Assert.Single(postulees);
            Assert.Equal(postulee.Id, seule.Id);
            Assert.Equal(2, seule.Historique.Count);
        }
    }

    public void Dispose() => _base.Dispose();

    private static Candidature CreerCandidaturePostulee(Guid offreId)
    {
        var candidature = Candidature.Creer(offreId);
        candidature.ChangerStatut(StatutCandidature.Postulee, _aujourdhui);
        return candidature;
    }

    /// <summary>Enregistre une entreprise et une offre (clés étrangères requises) et retourne l'identifiant de l'offre.</summary>
    private async Task<Guid> CreerOffreAsync()
    {
        var entreprise = Entreprise.Creer("Contoso");
        var offre = OffreEmploi.Creer("Développeur .NET", "Description.", entreprise.Id);

        await using var contexte = _base.CreerContexte();
        contexte.Entreprises.Add(entreprise);
        await contexte.SaveChangesAsync();
        contexte.OffresEmploi.Add(offre);
        await contexte.SaveChangesAsync();

        return offre.Id;
    }
}
