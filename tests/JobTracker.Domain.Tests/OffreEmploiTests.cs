using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests;

public class OffreEmploiTests
{
    private static OffreEmploi CreerOffre() =>
        OffreEmploi.Creer("Développeur .NET", "Description du poste", Guid.NewGuid());

    [Fact]
    public void AjouterCompetence_DoublonCasseDifferente_LanceDomainException()
    {
        var offre = CreerOffre();
        offre.AjouterCompetence(CompetenceRequise.Creer("Angular"));

        Assert.Throws<DomainException>(
            () => offre.AjouterCompetence(CompetenceRequise.Creer("  angular ", ImportanceCompetence.Souhaitee)));
        Assert.Single(offre.Competences);
    }

    [Fact]
    public void Creer_EntrepriseIdVide_LanceDomainException()
    {
        Assert.Throws<DomainException>(
            () => OffreEmploi.Creer("Développeur .NET", "Description du poste", Guid.Empty));
    }

    [Theory]
    [InlineData("pas une url")]
    [InlineData("ftp://exemple.com/offre")]
    public void Creer_UrlInvalide_LanceDomainException(string url)
    {
        Assert.Throws<DomainException>(
            () => OffreEmploi.Creer("Développeur .NET", "Description du poste", Guid.NewGuid(), url: url));
    }

    [Fact]
    public void RetirerCompetence_NomCasseDifferente_RetireLaCompetence()
    {
        var offre = CreerOffre();
        offre.AjouterCompetence(CompetenceRequise.Creer("SQL Server"));

        offre.RetirerCompetence("sql server");

        Assert.Empty(offre.Competences);
    }
}
