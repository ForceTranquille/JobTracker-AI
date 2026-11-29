using JobTracker.Domain.Common;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Tests;

public class SalaireTests
{
    [Fact]
    public void Creer_MinimumSuperieurAuMaximum_LanceDomainException()
    {
        Assert.Throws<DomainException>(() => Salaire.Creer(90_000m, 70_000m));
    }

    [Fact]
    public void Creer_MontantNegatif_LanceDomainException()
    {
        Assert.Throws<DomainException>(() => Salaire.Creer(-1m, 70_000m));
    }

    [Fact]
    public void Creer_FourchetteValide_UtiliseCadParDefaut()
    {
        var salaire = Salaire.Creer(70_000m, 90_000m);

        Assert.Equal("CAD", salaire.Devise);
        Assert.Equal(Salaire.Creer(70_000m, 90_000m, "cad"), salaire);
    }
}
