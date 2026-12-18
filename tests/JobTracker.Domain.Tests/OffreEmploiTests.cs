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
    public void Modifier_ValeursValides_RemplaceLesChampsEtEffaceLesFacultatifsVides()
    {
        var offre = OffreEmploi.Creer("Ancien titre", "Ancienne description", Guid.NewGuid(), url: "https://exemple.com/1", localisation: "Laval");
        var entreprise = Guid.NewGuid();

        offre.Modifier("Développeur C#", "Nouvelle description", entreprise, TypeEmploi.Contrat, ModeTravail.Teletravail, " ", null, new DateOnly(2026, 12, 17));

        Assert.Equal("Développeur C#", offre.Titre);
        Assert.Equal(entreprise, offre.EntrepriseId);
        Assert.Equal(ModeTravail.Teletravail, offre.ModeTravail);
        Assert.Null(offre.Url);
        Assert.Null(offre.Localisation);
        Assert.Equal(new DateOnly(2026, 12, 17), offre.DatePublication);
        Assert.NotNull(offre.UpdatedAtUtc);
    }

    [Fact]
    public void Modifier_UrlInvalide_LaisseLOffreIntacte()
    {
        var offre = CreerOffre();

        Assert.Throws<DomainException>(() => offre.Modifier(
            "Autre titre", "Autre description", offre.EntrepriseId, TypeEmploi.TempsPlein, ModeTravail.Hybride, "ftp://x", null, null));
        Assert.Equal("Développeur .NET", offre.Titre);
    }

    [Fact]
    public void RemplacerCompetences_RemplaceLaListeEtRefuseLesDoublons()
    {
        var offre = CreerOffre();
        offre.AjouterCompetence(CompetenceRequise.Creer("Angular"));

        offre.RemplacerCompetences([CompetenceRequise.Creer("C#"), CompetenceRequise.Creer("SQL Server")]);

        Assert.Equal(["C#", "SQL Server"], offre.Competences.Select(c => c.Nom));
        Assert.Throws<DomainException>(
            () => offre.RemplacerCompetences([CompetenceRequise.Creer("C#"), CompetenceRequise.Creer("c#")]));
        Assert.Equal(2, offre.Competences.Count);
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
