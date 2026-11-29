using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Candidatures.CreerCandidature;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Features.Candidatures;

public class CreerCandidatureCommandHandlerTests
{
    private readonly FakeOffreEmploiRepository _offres = new();
    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private CreerCandidatureCommandHandler CreerHandler() => new(_offres, _candidatures, _unitOfWork);

    [Fact]
    public async Task Handle_OffreExistante_CreeEtSauvegardeCandidature()
    {
        var offre = OffreEmploi.Creer("Développeur .NET", "Description du poste", Guid.NewGuid());
        _offres.Offres.Add(offre);

        var id = await CreerHandler().Handle(
            new CreerCandidatureCommand(offre.Id, "Recommandé par un ancien collègue"),
            CancellationToken.None);

        var candidature = Assert.Single(_candidatures.Candidatures);
        Assert.Equal(id, candidature.Id);
        Assert.Equal(offre.Id, candidature.OffreEmploiId);
        Assert.Equal(StatutCandidature.Brouillon, candidature.Statut);
        Assert.Equal("Recommandé par un ancien collègue", candidature.Notes);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_OffreInconnue_LanceNotFoundException()
    {
        var offreIdInconnue = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => CreerHandler().Handle(new CreerCandidatureCommand(offreIdInconnue), CancellationToken.None));

        Assert.Equal(nameof(OffreEmploi), exception.Entite);
        Assert.Equal(offreIdInconnue, exception.Id);
        Assert.Empty(_candidatures.Candidatures);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }
}
