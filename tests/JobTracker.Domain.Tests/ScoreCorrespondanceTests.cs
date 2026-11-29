using JobTracker.Domain.Common;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests;

public class ScoreCorrespondanceTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Creer_ValeurHorsBornes_LanceDomainException(int valeur)
    {
        Assert.Throws<DomainException>(() => ScoreCorrespondance.Creer(valeur, null, null, DateTime.UtcNow));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Creer_ValeurAuxBornes_EstAcceptee(int valeur)
    {
        var score = ScoreCorrespondance.Creer(valeur, ["C#", "  "], null, DateTime.UtcNow);

        Assert.Equal(valeur, score.Valeur);
        Assert.Equal("C#", Assert.Single(score.PointsForts));
        Assert.Empty(score.Manques);
    }

    [Fact]
    public void Equals_MemesValeurs_SontEgaux()
    {
        var date = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

        var premier = ScoreCorrespondance.Creer(75, ["C#"], ["Azure"], date);
        var second = ScoreCorrespondance.Creer(75, ["C#"], ["Azure"], date);

        Assert.Equal(premier, second);
    }
}
