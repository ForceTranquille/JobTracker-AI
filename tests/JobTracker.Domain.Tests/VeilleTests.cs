using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;

namespace JobTracker.Domain.Tests;

public class VeilleTests
{
    [Fact]
    public void Creer_nettoie_les_villes_et_normalise_le_pays()
    {
        var veille = Veille.Creer(" Full stack ", ".NET Angular", " CA ", ["Laval", " laval ", "", "Montréal"]);

        Assert.Equal("Full stack", veille.Nom);
        Assert.Equal("ca", veille.Pays);
        Assert.Equal(new[] { "Laval", "Montréal" }, veille.Lieux);
        Assert.True(veille.Active);
    }

    [Fact]
    public void Creer_sans_pays_cherche_au_Canada()
    {
        Assert.Equal("ca", Veille.Creer("C#", "C#", null, null).Pays);
    }

    [Fact]
    public void Creer_refuse_un_pays_inconnu()
    {
        Assert.Throws<DomainException>(() => Veille.Creer("C#", "C#", "zz", null));
    }

    [Fact]
    public void Creer_refuse_trop_de_villes()
    {
        var villes = Enumerable.Range(1, Veille.NombreMaxLieux + 1).Select(i => $"Ville {i}");
        Assert.Throws<DomainException>(() => Veille.Creer("C#", "C#", "ca", villes));
    }

    [Fact]
    public void Modifier_remplace_les_champs()
    {
        var veille = Veille.Creer("C#", "C#", "ca", ["Laval"]);

        veille.Modifier("Golfe", ".NET", "ae", null, active: false);

        Assert.Equal("Golfe", veille.Nom);
        Assert.Equal("ae", veille.Pays);
        Assert.Empty(veille.Lieux);
        Assert.False(veille.Active);
        Assert.NotNull(veille.UpdatedAtUtc);
    }
}
