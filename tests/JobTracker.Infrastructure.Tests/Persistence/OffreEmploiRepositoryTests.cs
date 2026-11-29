using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;
using JobTracker.Infrastructure.Persistence;
using JobTracker.Infrastructure.Persistence.Repositories;

namespace JobTracker.Infrastructure.Tests.Persistence;

public sealed class OffreEmploiRepositoryTests : IDisposable
{
    private readonly BaseDeDonneesSqlite _base = new();

    [Fact]
    public async Task Offre_avec_salaire_et_competences_est_relue_a_l_identique()
    {
        var entreprise = Entreprise.Creer("Contoso", "Montréal");
        var offre = OffreEmploi.Creer(
            "Développeur .NET",
            "Développement d'API ASP.NET Core.",
            entreprise.Id,
            TypeEmploi.TempsPlein,
            ModeTravail.Hybride,
            salaire: Salaire.Creer(70000m, 90000m),
            datePublication: new DateOnly(2026, 11, 1));
        offre.AjouterCompetence(CompetenceRequise.Creer("C#", ImportanceCompetence.Obligatoire, 3));
        offre.AjouterCompetence(CompetenceRequise.Creer("Angular", ImportanceCompetence.Souhaitee));

        await using (var contexte = _base.CreerContexte())
        {
            await new EntrepriseRepository(contexte).AjouterAsync(entreprise);
            await new OffreEmploiRepository(contexte).AjouterAsync(offre);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relue = await new OffreEmploiRepository(contexte).ObtenirParIdAsync(offre.Id);

            Assert.NotNull(relue);
            Assert.Equal("Développeur .NET", relue.Titre);
            Assert.Equal(entreprise.Id, relue.EntrepriseId);
            Assert.Equal(ModeTravail.Hybride, relue.ModeTravail);
            Assert.Equal(new DateOnly(2026, 11, 1), relue.DatePublication);

            Assert.NotNull(relue.Salaire);
            Assert.Equal(70000m, relue.Salaire.Minimum);
            Assert.Equal(90000m, relue.Salaire.Maximum);
            Assert.Equal("CAD", relue.Salaire.Devise);

            Assert.Equal(2, relue.Competences.Count);
            var csharp = Assert.Single(relue.Competences, c => c.Nom == "C#");
            Assert.Equal(ImportanceCompetence.Obligatoire, csharp.Importance);
            Assert.Equal(3, csharp.AnneesMinimum);
            var angular = Assert.Single(relue.Competences, c => c.Nom == "Angular");
            Assert.Equal(ImportanceCompetence.Souhaitee, angular.Importance);
            Assert.Null(angular.AnneesMinimum);
        }
    }

    [Fact]
    public async Task Offre_sans_salaire_est_relue_avec_un_salaire_null()
    {
        var entreprise = Entreprise.Creer("Fabrikam");
        var offre = OffreEmploi.Creer("Analyste", "Analyse fonctionnelle.", entreprise.Id);

        await using (var contexte = _base.CreerContexte())
        {
            contexte.Entreprises.Add(entreprise);
            contexte.OffresEmploi.Add(offre);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relue = await new OffreEmploiRepository(contexte).ObtenirParIdAsync(offre.Id);

            Assert.NotNull(relue);
            Assert.Null(relue.Salaire);
            Assert.Empty(relue.Competences);
        }
    }

    public void Dispose() => _base.Dispose();
}
