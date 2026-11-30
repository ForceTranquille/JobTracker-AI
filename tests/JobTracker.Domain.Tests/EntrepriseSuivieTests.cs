using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;

namespace JobTracker.Domain.Tests;

public class EntrepriseSuivieTests
{
    [Theory]
    [InlineData("CGI", "CGI inc.")]
    [InlineData("Banque Nationale", "Banque Nationale du Canada")]
    [InlineData("Hydro-Québec", "HYDRO QUEBEC")]
    [InlineData("Desjardins", "Mouvement Desjardins")]
    public void Correspond_reconnait_le_meme_employeur(string suivie, string offre)
    {
        Assert.True(EntrepriseSuivie.Creer(suivie).Correspond(offre));
    }

    [Theory]
    [InlineData("CGI", "CGIS Logistique")]
    [InlineData("Desjardins", "")]
    [InlineData("Desjardins", null)]
    public void Correspond_ignore_les_autres_employeurs(string suivie, string? offre)
    {
        Assert.False(EntrepriseSuivie.Creer(suivie).Correspond(offre));
    }

    [Fact]
    public void Creer_refuse_un_nom_sans_lettre_ni_chiffre()
    {
        Assert.Throws<DomainException>(() => EntrepriseSuivie.Creer("..."));
    }
}
