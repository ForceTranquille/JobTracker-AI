using JobTracker.Domain.Referentiels;

namespace JobTracker.Domain.Tests;

public class ProvincesCanadaTests
{
    [Fact]
    public void Couvre_les_dix_provinces_et_les_trois_territoires()
    {
        Assert.Equal(13, ProvincesCanada.Toutes.Select(p => p.Code).Distinct().Count());
    }

    [Theory]
    [InlineData("Toronto, Ontario", "ON")]
    [InlineData("Laval, QC", "QC")]
    [InlineData("Montréal, Québec, Canada", "QC")]
    [InlineData("Vancouver, british columbia", "BC")]
    [InlineData("rue Ontario, Montréal", null)]
    [InlineData("Travail on site", null)]
    [InlineData("ON-SITE", null)]
    [InlineData("Ottawa ON K1A 0B1", "ON")]
    [InlineData("Canada", null)]
    [InlineData(null, null)]
    public void Deduit_la_province_du_lieu(string? lieu, string? attendu)
    {
        Assert.Equal(attendu, ProvincesCanada.Deduire(lieu)?.Code);
    }
}
