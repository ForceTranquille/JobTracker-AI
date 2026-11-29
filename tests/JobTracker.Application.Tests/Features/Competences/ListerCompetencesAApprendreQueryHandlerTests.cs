using JobTracker.Application.Features.Competences.ListerCompetencesAApprendre;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.Competences;

public class ListerCompetencesAApprendreQueryHandlerTests
{
    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeProfilRepository _profils = new();

    private ListerCompetencesAApprendreQueryHandler CreerHandler() => new(_candidatures, _offres, _profils);

    private Candidature AjouterCandidature(params string[] competences)
    {
        var offre = OffreEmploi.Creer("Poste", "Description", Guid.NewGuid());
        foreach (var competence in competences)
        {
            offre.AjouterCompetence(CompetenceRequise.Creer(competence));
        }

        _offres.Offres.Add(offre);
        var candidature = Candidature.Creer(offre.Id);
        _candidatures.Candidatures.Add(candidature);
        return candidature;
    }

    [Fact]
    public async Task Handle_AgregeEtTrieLesCompetencesManquantes()
    {
        var profil = Profil.Creer("Jean Tremblay", "Développeur", "CV", 5);
        profil.AjouterCompetence(Competence.Creer("C#", 5));
        _profils.Profil = profil;

        AjouterCandidature("C#", "Kubernetes", "Docker");
        AjouterCandidature("k8s", "Azure");
        var terminee = AjouterCandidature("Kubernetes", "Python");
        terminee.ChangerStatut(StatutCandidature.Abandonnee, new DateOnly(2026, 11, 28));

        var resultat = await CreerHandler().Handle(new ListerCompetencesAApprendreQuery(), CancellationToken.None);

        Assert.Collection(
            resultat,
            c =>
            {
                Assert.Equal("Kubernetes", c.Nom);
                Assert.Equal(2, c.NombreOffres);
            },
            c => Assert.Equal(("Azure", 1), (c.Nom, c.NombreOffres)),
            c => Assert.Equal(("Docker", 1), (c.Nom, c.NombreOffres)));
    }

    [Fact]
    public async Task Handle_SansProfil_RetourneListeVide()
    {
        AjouterCandidature("Kubernetes");

        var resultat = await CreerHandler().Handle(new ListerCompetencesAApprendreQuery(), CancellationToken.None);

        Assert.Empty(resultat);
    }
}
