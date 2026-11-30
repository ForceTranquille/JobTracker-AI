using JobTracker.Domain.Enums;
using JobTracker.Domain.Services;

namespace JobTracker.Domain.Tests.Services;

public class DetecteurModeTravailTests
{
    [Theory]
    [InlineData("Développeur .NET (hybride)", null, "", ModeTravail.Hybride)]
    [InlineData("Developer", null, "Hybrid role, 3 days per week in office.", ModeTravail.Hybride)]
    [InlineData("Développeur", null, "Télétravail 2 jours par semaine, 3 jours par semaine au bureau.", ModeTravail.Hybride)]
    [InlineData("Développeur C# - Télétravail", null, "", ModeTravail.Teletravail)]
    [InlineData("Senior .NET Developer", "Remote", "", ModeTravail.Teletravail)]
    [InlineData("Analyste", null, "Travail 100 % à distance partout au Québec.", ModeTravail.Teletravail)]
    [InlineData("Analyste", null, "Poste sur place à Laval, pas de télétravail.", ModeTravail.Presentiel)]
    [InlineData("Developer", null, "On-site position in Montreal.", ModeTravail.Presentiel)]
    public void Detecter_reconnait_le_mode(string titre, string? lieu, string extrait, ModeTravail attendu)
    {
        Assert.Equal(attendu, DetecteurModeTravail.Detecter(titre, lieu, extrait));
    }

    [Fact]
    public void Detecter_retourne_null_sans_mention()
    {
        Assert.Null(DetecteurModeTravail.Detecter("Développeur .NET", "Laval", "C# et Angular."));
    }
}
