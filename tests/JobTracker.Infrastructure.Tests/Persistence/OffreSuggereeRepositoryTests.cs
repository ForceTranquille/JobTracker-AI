using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;
using JobTracker.Infrastructure.Persistence;
using JobTracker.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Tests.Persistence;

public sealed class OffreSuggereeRepositoryTests : IDisposable
{
    private static readonly DateTime CollecteeLe = new(2026, 11, 29, 12, 30, 0, DateTimeKind.Utc);

    private readonly BaseDeDonneesSqlite _base = new();

    private static OffreSuggeree Creer(string idExterne, int? score = null, string source = "Adzuna")
    {
        var offre = OffreSuggeree.Creer(
            source,
            idExterne,
            "Développeur .NET",
            "Contoso",
            $"https://www.adzuna.ca/land/ad/{idExterne}",
            "Extrait de l'offre.",
            CollecteeLe,
            lieu: "Laval, Québec",
            datePublication: new DateOnly(2026, 11, 28),
            salaire: Salaire.Creer(80000m, 95000m));
        offre.DefinirCompetences(
        [
            CompetenceRequise.Creer("C#", ImportanceCompetence.Obligatoire, 3),
            CompetenceRequise.Creer("Angular", ImportanceCompetence.Souhaitee),
        ]);
        if (score is { } valeur)
        {
            offre.EnregistrerScore(ScoreCorrespondance.Creer(valeur, ["C# (obligatoire)"], ["Angular (souhaitée)"], CollecteeLe));
        }

        return offre;
    }

    [Fact]
    public async Task Offre_suggeree_est_relue_a_l_identique()
    {
        var offre = Creer("4321", score: 72);

        await using (var contexte = _base.CreerContexte())
        {
            await new OffreSuggereeRepository(contexte).AjouterAsync(offre);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relue = await new OffreSuggereeRepository(contexte).ObtenirParIdAsync(offre.Id);

            Assert.NotNull(relue);
            Assert.Equal("Adzuna", relue.Source);
            Assert.Equal("4321", relue.IdExterne);
            Assert.Equal("Laval, Québec", relue.Lieu);
            Assert.Equal(new DateOnly(2026, 11, 28), relue.DatePublication);
            Assert.Equal(StatutSuggestion.Nouvelle, relue.Statut);
            Assert.Equal(CollecteeLe, relue.CollecteeLeUtc);
            Assert.Equal(Salaire.Creer(80000m, 95000m), relue.Salaire);
            Assert.NotNull(relue.Score);
            Assert.Equal(72, relue.Score.Valeur);
            Assert.Equal(new[] { "C# (obligatoire)" }, relue.Score.PointsForts);
            Assert.Equal(new[] { "Angular (souhaitée)" }, relue.Score.Manques);
            Assert.Equal(2, relue.Competences.Count);
            Assert.Equal(3, relue.Competences.Single(c => c.Nom == "C#").AnneesMinimum);
        }
    }

    [Fact]
    public async Task ExisteAsync_et_index_unique_par_source_et_identifiant_externe()
    {
        await using (var contexte = _base.CreerContexte())
        {
            contexte.OffresSuggerees.Add(Creer("1"));
            contexte.OffresSuggerees.Add(Creer("1", source: "Exemple"));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var depot = new OffreSuggereeRepository(contexte);
            Assert.True(await depot.ExisteAsync("Adzuna", "1"));
            Assert.True(await depot.ExisteAsync("Exemple", "1"));
            Assert.False(await depot.ExisteAsync("Adzuna", "2"));

            contexte.OffresSuggerees.Add(Creer("1"));
            await Assert.ThrowsAsync<DbUpdateException>(() => contexte.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task ListerAsync_filtre_par_statut_et_score_minimal_et_les_changements_sont_enregistres()
    {
        var ignoree = Creer("1", score: 90);
        var faible = Creer("2", score: 30);
        var sansScore = Creer("3");
        await using (var contexte = _base.CreerContexte())
        {
            contexte.OffresSuggerees.AddRange(ignoree, faible, sansScore);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var suivie = await new OffreSuggereeRepository(contexte).ObtenirParIdAsync(ignoree.Id);
            suivie!.Ignorer();
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var depot = new OffreSuggereeRepository(contexte);

            var nouvelles = await depot.ListerAsync(StatutSuggestion.Nouvelle, null);
            var nouvellesScore50 = await depot.ListerAsync(StatutSuggestion.Nouvelle, 50);
            var ignorees = await depot.ListerAsync(StatutSuggestion.Ignoree, null);
            var toutes = await depot.ListerAsync(null, 25);

            Assert.Equal(2, nouvelles.Count);
            Assert.Empty(nouvellesScore50);
            Assert.Equal(ignoree.Id, Assert.Single(ignorees).Id);
            Assert.Equal(2, toutes.Count);
        }
    }

    [Fact]
    public async Task TrouverParNomAsync_ignore_la_casse_et_les_espaces()
    {
        var entreprise = Entreprise.Creer("Contoso Ltée");
        await using (var contexte = _base.CreerContexte())
        {
            contexte.Entreprises.Add(entreprise);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var depot = new EntrepriseRepository(contexte);

            Assert.Equal(entreprise.Id, (await depot.TrouverParNomAsync("  CONTOSO ltée "))?.Id);
            Assert.Null(await depot.TrouverParNomAsync("Fabrikam"));
        }
    }

    public void Dispose() => _base.Dispose();
}
