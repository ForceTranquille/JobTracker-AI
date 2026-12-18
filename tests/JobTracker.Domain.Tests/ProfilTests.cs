using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests;

public class ProfilTests
{
    private static Profil CreerProfil() =>
        Profil.Creer("Jean Tremblay", "Développeur Full Stack", "Texte du CV", 5);

    [Fact]
    public void AjouterCompetence_Doublon_LanceDomainException()
    {
        var profil = CreerProfil();
        profil.AjouterCompetence(Competence.Creer("C#", 5));

        Assert.Throws<DomainException>(() => profil.AjouterCompetence(Competence.Creer("c#", 2)));
        Assert.Single(profil.Competences);
    }

    [Fact]
    public void ModifierCoordonnees_ValeursValides_SontNettoyeesEtAffichees()
    {
        var profil = CreerProfil();

        profil.ModifierCoordonnees(
            " jean@exemple.com ",
            "514 555-0123",
            "Sainte-Julienne, QC",
            "https://www.linkedin.com/in/jean/",
            "  ");

        Assert.Equal("jean@exemple.com", profil.Courriel);
        Assert.Null(profil.SiteWeb);
        Assert.Equal(
            ["Sainte-Julienne, QC", "jean@exemple.com", "514 555-0123", "linkedin.com/in/jean"],
            profil.CoordonneesAffichees());
    }

    [Theory]
    [InlineData("jean.exemple.com")]
    [InlineData("jean@exemple")]
    [InlineData("jean @exemple.com")]
    [InlineData("jean@@exemple.com")]
    public void ModifierCoordonnees_CourrielInvalide_LanceDomainException(string courriel)
    {
        var profil = CreerProfil();

        Assert.Throws<DomainException>(() => profil.ModifierCoordonnees(courriel, null, null, null, null));
    }

    [Fact]
    public void ModifierCoordonnees_LienSansHttp_LanceDomainException()
    {
        var profil = CreerProfil();

        Assert.Throws<DomainException>(
            () => profil.ModifierCoordonnees(null, null, null, "linkedin.com/in/jean", null));
    }

    [Fact]
    public void Creer_AnneesExperienceNegatives_LanceDomainException()
    {
        Assert.Throws<DomainException>(
            () => Profil.Creer("Jean Tremblay", "Développeur Full Stack", "Texte du CV", -1));
    }

    [Fact]
    public void RetirerCompetence_CompetenceExistante_EstRetiree()
    {
        var profil = CreerProfil();
        profil.AjouterCompetence(Competence.Creer("Angular", 3));

        profil.RetirerCompetence("ANGULAR");

        Assert.Empty(profil.Competences);
    }
}
