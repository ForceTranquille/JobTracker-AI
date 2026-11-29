using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.Candidatures;

public class CalculerScoreCandidatureCommandHandlerTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 11, 28, 15, 30, 0, TimeSpan.Zero);

    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeProfilRepository _profils = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private CalculerScoreCandidatureCommandHandler CreerHandler() =>
        new(_candidatures, _offres, _profils, _unitOfWork, new FakeTimeProvider(Maintenant));

    private Candidature CreerCandidature()
    {
        var offre = OffreEmploi.Creer("Développeur .NET", "Description", Guid.NewGuid());
        offre.AjouterCompetence(CompetenceRequise.Creer("C#"));
        offre.AjouterCompetence(CompetenceRequise.Creer("Kubernetes"));
        _offres.Offres.Add(offre);

        var candidature = Candidature.Creer(offre.Id);
        _candidatures.Candidatures.Add(candidature);
        return candidature;
    }

    [Fact]
    public async Task Handle_EnregistreLeScoreSurLaCandidature()
    {
        var candidature = CreerCandidature();
        var profil = Profil.Creer("Jean Tremblay", "Développeur", "CV", 5);
        profil.AjouterCompetence(Competence.Creer("C#", 5));
        _profils.Profil = profil;

        var dto = await CreerHandler().Handle(
            new CalculerScoreCandidatureCommand(candidature.Id),
            CancellationToken.None);

        Assert.NotNull(candidature.Score);
        Assert.Equal(dto.Valeur, candidature.Score.Valeur);
        Assert.InRange(dto.Valeur, 1, 99);
        Assert.Contains("C# (obligatoire)", dto.PointsForts);
        Assert.Contains("Kubernetes (obligatoire)", dto.Manques);
        Assert.Equal(Maintenant.UtcDateTime, dto.CalculeLeUtc);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_SansProfil_LanceValidationApplicationException()
    {
        var candidature = CreerCandidature();

        var exception = await Assert.ThrowsAsync<ValidationApplicationException>(
            () => CreerHandler().Handle(new CalculerScoreCandidatureCommand(candidature.Id), CancellationToken.None));

        Assert.True(exception.Erreurs.ContainsKey("Profil"));
        Assert.Null(candidature.Score);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_CandidatureInconnue_LanceNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreerHandler().Handle(new CalculerScoreCandidatureCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
