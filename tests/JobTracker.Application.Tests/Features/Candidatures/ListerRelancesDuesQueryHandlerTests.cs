using JobTracker.Application.Features.Candidatures.ListerRelancesDues;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Features.Candidatures;

public class ListerRelancesDuesQueryHandlerTests
{
    private static readonly DateOnly Aujourdhui = new(2026, 11, 28);

    /// <summary>
    /// Crée une candidature postulée dont la relance tombe à <paramref name="dateRelance"/>.
    /// La relance est planifiée « dans le passé » (un mois plus tôt) pour pouvoir obtenir une échéance atteinte.
    /// </summary>
    private static Candidature CreerCandidatureAvecRelance(DateOnly dateRelance)
    {
        var ilYaUnMois = Aujourdhui.AddMonths(-1);
        var candidature = Candidature.Creer(Guid.NewGuid());
        candidature.ChangerStatut(StatutCandidature.Postulee, ilYaUnMois);
        candidature.PlanifierRelance(dateRelance, ilYaUnMois);
        return candidature;
    }

    [Fact]
    public async Task Handle_RetourneUniquementLesRelancesDues()
    {
        var dueHier = CreerCandidatureAvecRelance(Aujourdhui.AddDays(-1));
        var dueAujourdhui = CreerCandidatureAvecRelance(Aujourdhui);
        var future = CreerCandidatureAvecRelance(Aujourdhui.AddDays(5));
        var sansRelance = Candidature.Creer(Guid.NewGuid());

        var depot = new FakeCandidatureRepository();
        depot.Candidatures.AddRange([future, dueAujourdhui, sansRelance, dueHier]);
        var handler = new ListerRelancesDuesQueryHandler(depot, new FakeTimeProvider(Aujourdhui));

        var resultat = await handler.Handle(new ListerRelancesDuesQuery(), CancellationToken.None);

        Assert.Collection(
            resultat,
            dto => Assert.Equal(dueHier.Id, dto.Id),
            dto => Assert.Equal(dueAujourdhui.Id, dto.Id));
        Assert.All(resultat, dto => Assert.True(dto.RelanceEstDue));
    }
}
