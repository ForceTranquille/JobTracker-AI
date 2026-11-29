using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using JobTracker.Infrastructure.Persistence;
using JobTracker.Infrastructure.Persistence.Repositories;

namespace JobTracker.Infrastructure.Tests.Persistence;

public sealed class ProfilRepositoryTests : IDisposable
{
    private readonly BaseDeDonneesSqlite _base = new();

    [Fact]
    public async Task Profil_et_competences_sont_relus_a_l_identique()
    {
        var profil = Profil.Creer("Jean Tremblay", "Développeur Full Stack .NET", "Texte du CV.", 5);
        profil.AjouterCompetence(Competence.Creer("C#", 5));
        profil.AjouterCompetence(Competence.Creer("Angular", 3));

        await using (var contexte = _base.CreerContexte())
        {
            await new ProfilRepository(contexte).AjouterAsync(profil);
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relu = await new ProfilRepository(contexte).ObtenirAsync();

            Assert.NotNull(relu);
            Assert.Equal(profil.Id, relu.Id);
            Assert.Equal("Jean Tremblay", relu.NomComplet);
            Assert.Equal(5, relu.AnneesExperience);
            Assert.Equal(2, relu.Competences.Count);
            Assert.Contains(relu.Competences, c => c.Nom == "C#" && c.AnneesExperience == 5);
            Assert.Contains(relu.Competences, c => c.Nom == "Angular" && c.AnneesExperience == 3);
        }
    }

    [Fact]
    public async Task Retrait_d_une_competence_est_enregistre()
    {
        var profil = Profil.Creer("Jean Tremblay", "Développeur", "CV.", 2);
        profil.AjouterCompetence(Competence.Creer("C#", 2));
        profil.AjouterCompetence(Competence.Creer("Java", 1));

        await using (var contexte = _base.CreerContexte())
        {
            contexte.Profils.Add(profil);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var charge = await new ProfilRepository(contexte).ObtenirAsync();
            Assert.NotNull(charge);
            charge.RetirerCompetence("java");
            await new UnitOfWork(contexte).SauvegarderAsync();
        }

        await using (var contexte = _base.CreerContexte())
        {
            var relu = await new ProfilRepository(contexte).ObtenirAsync();

            Assert.NotNull(relu);
            var restante = Assert.Single(relu.Competences);
            Assert.Equal("C#", restante.Nom);
        }
    }

    public void Dispose() => _base.Dispose();
}
