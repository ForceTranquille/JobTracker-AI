using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.OffresEmploi.AnalyserOffreEmploi;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Tests.Features.OffresEmploi;

public class AnalyserOffreEmploiCommandHandlerTests
{
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeServiceIa _serviceIa = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private AnalyserOffreEmploiCommandHandler CreerHandler() =>
        new(
            _offres,
            _serviceIa,
            new ActualisateurScores(
                new FakeCandidatureRepository(), _offres, new FakeProfilRepository(), new FakeTimeProvider(DateTimeOffset.UnixEpoch)),
            _unitOfWork);

    [Fact]
    public async Task Handle_AjouteLesCompetencesExtraitesSansDoublon()
    {
        var offre = OffreEmploi.Creer("Développeur .NET", "C#, Angular, ASP.NET Core et .NET.", Guid.NewGuid());
        offre.AjouterCompetence(CompetenceRequise.Creer("C#"));
        _offres.Offres.Add(offre);

        _serviceIa.CompetencesRetournees.AddRange(
        [
            new CompetenceExtraite("c#", Obligatoire: true, AnneesMinimum: 3),       // déjà présente (casse)
            new CompetenceExtraite("Angular", Obligatoire: false, AnneesMinimum: null),
            new CompetenceExtraite("ASP.NET Core", Obligatoire: true, AnneesMinimum: 2),
            new CompetenceExtraite(".NET", Obligatoire: true, AnneesMinimum: null),  // équivalente à ASP.NET Core
            new CompetenceExtraite("   ", Obligatoire: true, AnneesMinimum: null),   // nom vide
            new CompetenceExtraite(new string('x', 150), Obligatoire: true, AnneesMinimum: null), // trop long
        ]);

        var dto = await CreerHandler().Handle(new AnalyserOffreEmploiCommand(offre.Id), CancellationToken.None);

        Assert.Equal(new[] { "C#", "Angular", "ASP.NET Core" }, offre.Competences.Select(c => c.Nom));
        Assert.Equal(ImportanceCompetence.Souhaitee, offre.Competences.Single(c => c.Nom == "Angular").Importance);
        Assert.Equal(2, offre.Competences.Single(c => c.Nom == "ASP.NET Core").AnneesMinimum);
        Assert.Equal(3, dto.Competences.Count);
        Assert.Equal(offre.Description, _serviceIa.DernierTexteAnalyse);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_OffreInconnue_LanceNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreerHandler().Handle(new AnalyserOffreEmploiCommand(Guid.NewGuid()), CancellationToken.None));

        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_ServiceIaEnPanne_PropageLExceptionSansSauvegarder()
    {
        var offre = OffreEmploi.Creer("Développeur .NET", "Description", Guid.NewGuid());
        _offres.Offres.Add(offre);
        _serviceIa.Echouer = true;

        await Assert.ThrowsAsync<ServiceIaIndisponibleException>(
            () => CreerHandler().Handle(new AnalyserOffreEmploiCommand(offre.Id), CancellationToken.None));

        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }
}
