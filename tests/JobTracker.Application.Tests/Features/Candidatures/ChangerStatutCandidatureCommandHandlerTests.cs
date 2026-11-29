using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Candidatures.ChangerStatutCandidature;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Features.Candidatures;

public class ChangerStatutCandidatureCommandHandlerTests
{
    private static readonly DateOnly Aujourdhui = new(2026, 11, 28);

    private readonly FakeCandidatureRepository _candidatures = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private ChangerStatutCandidatureCommandHandler CreerHandler() =>
        new(_candidatures, _unitOfWork, new FakeTimeProvider(Aujourdhui));

    [Fact]
    public async Task Handle_BrouillonVersPostulee_FixeDateCandidatureAvecLaDateDuJour()
    {
        var candidature = Candidature.Creer(Guid.NewGuid());
        _candidatures.Candidatures.Add(candidature);

        await CreerHandler().Handle(
            new ChangerStatutCandidatureCommand(candidature.Id, StatutCandidature.Postulee, "Envoyée par courriel"),
            CancellationToken.None);

        Assert.Equal(StatutCandidature.Postulee, candidature.Statut);
        Assert.Equal(Aujourdhui, candidature.DateCandidature);
        Assert.Equal("Envoyée par courriel", candidature.Historique.Last().Commentaire);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_TransitionInvalide_LanceDomainExceptionSansSauvegarder()
    {
        var candidature = Candidature.Creer(Guid.NewGuid());
        _candidatures.Candidatures.Add(candidature);

        await Assert.ThrowsAsync<DomainException>(
            () => CreerHandler().Handle(
                new ChangerStatutCandidatureCommand(candidature.Id, StatutCandidature.Offre),
                CancellationToken.None));

        Assert.Equal(StatutCandidature.Brouillon, candidature.Statut);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_CandidatureInconnue_LanceNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreerHandler().Handle(
                new ChangerStatutCandidatureCommand(Guid.NewGuid(), StatutCandidature.Postulee),
                CancellationToken.None));
    }
}
