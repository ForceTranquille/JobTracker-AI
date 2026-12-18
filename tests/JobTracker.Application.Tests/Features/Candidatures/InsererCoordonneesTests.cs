using JobTracker.Application.Features.Candidatures.GenererCvAdapte;

namespace JobTracker.Application.Tests.Features.Candidatures;

public class InsererCoordonneesTests
{
    private static readonly string[] _coordonnees = ["Sainte-Julienne, QC", "rabi@exemple.com"];

    [Fact]
    public void InsererCoordonnees_AvecTitre_PlaceLaLigneSousLeTitre()
    {
        const string cv = "# Rabi Marhoum\nDéveloppeur .NET\n\n## Profil\nTexte.";

        var resultat = GenererCvAdapteCommandHandler.InsererCoordonnees(cv, _coordonnees);

        Assert.Equal(
            "# Rabi Marhoum\nDéveloppeur .NET\n> Sainte-Julienne, QC · rabi@exemple.com\n\n## Profil\nTexte.",
            resultat);
    }

    [Fact]
    public void InsererCoordonnees_SansTitre_PlaceLaLigneSousLeNom()
    {
        const string cv = "# Rabi Marhoum\n\n## Profil\nTexte.";

        var resultat = GenererCvAdapteCommandHandler.InsererCoordonnees(cv, _coordonnees);

        Assert.StartsWith("# Rabi Marhoum\n> Sainte-Julienne, QC · rabi@exemple.com\n", resultat);
    }

    [Fact]
    public void InsererCoordonnees_FinsDeLigneWindows_SontNormalisees()
    {
        const string cv = "# Rabi Marhoum\r\nDéveloppeur .NET\r\n## Profil";

        var resultat = GenererCvAdapteCommandHandler.InsererCoordonnees(cv, _coordonnees);

        Assert.Equal("# Rabi Marhoum\nDéveloppeur .NET\n> Sainte-Julienne, QC · rabi@exemple.com\n## Profil", resultat);
    }

    [Fact]
    public void InsererCoordonnees_SansCoordonnees_RenvoieLeTexteIntact()
    {
        const string cv = "# Rabi Marhoum\r\nDéveloppeur .NET";

        Assert.Same(cv, GenererCvAdapteCommandHandler.InsererCoordonnees(cv, ["", "  "]));
    }

    [Fact]
    public void InsererCoordonnees_SansLigneNom_PlaceLaLigneEnTete()
    {
        var resultat = GenererCvAdapteCommandHandler.InsererCoordonnees("Développeur .NET", _coordonnees);

        Assert.StartsWith("> Sainte-Julienne, QC · rabi@exemple.com\n\nDéveloppeur .NET", resultat);
    }

    [Fact]
    public void InsererCoordonnees_CoordonneesRecopieesParLeModele_SontRemplacees()
    {
        const string cv = "# Rabi Marhoum\nDéveloppeur .NET\nrabi@vieux.com | (514) 555-0123\n"
            + "> Ancienne ligne\nlinkedin.com/in/rabi\n\n## Profil\nJoignable au 514 555-0199.";

        var resultat = GenererCvAdapteCommandHandler.InsererCoordonnees(cv, _coordonnees);

        Assert.Equal(
            "# Rabi Marhoum\nDéveloppeur .NET\n> Sainte-Julienne, QC · rabi@exemple.com\n\n## Profil\nJoignable au 514 555-0199.",
            resultat);
    }

    [Fact]
    public void InsererCoordonnees_TitreQuiCiteUnLien_GardeSonTitre()
    {
        const string cv = "# Rabi Marhoum\nDéveloppeur .NET | github.com/rabi\nCourriel : rabi@vieux.com\n## Profil";

        var resultat = GenererCvAdapteCommandHandler.InsererCoordonnees(cv, _coordonnees);

        Assert.Equal("# Rabi Marhoum\nDéveloppeur .NET\n> Sainte-Julienne, QC · rabi@exemple.com\n## Profil", resultat);
    }
}
