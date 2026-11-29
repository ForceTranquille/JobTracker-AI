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
