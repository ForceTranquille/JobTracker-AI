using JobTracker.Domain.Services;

namespace JobTracker.Domain.Tests.Services;

public class SignatureOffreTests
{
    [Theory]
    [InlineData("Développeur .NET", "Contoso", "Laval, Québec", "Developpeur .NET (H/F)", "CONTOSO INC.", "Laval, QC")]
    [InlineData("Développeuse full stack - Hybride", "Desjardins", "Montréal, QC", "Développeur Full-Stack", "Desjardins", "Montreal (QC)")]
    [InlineData("Analyste-programmeur C# - Temps plein", "Genetec Inc", "Montréal", "Analyste programmeur C#", "Genetec", null)]
    [InlineData("Ingénieure logiciel", "Ubisoft Ltée", "Greater Montreal Area", "Ingénieur logiciel", "Ubisoft", "Montréal, Québec")]
    public void Correspond_ReconnaitLaMemeAnnonceEcriteAutrement(
        string titreA, string entrepriseA, string? lieuA, string titreB, string entrepriseB, string? lieuB)
    {
        var a = SignatureOffre.Calculer(titreA, entrepriseA, lieuA);
        var b = SignatureOffre.Calculer(titreB, entrepriseB, lieuB);

        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.True(a.Correspond(b), $"{a} ≠ {b}");
    }

    [Theory]
    [InlineData("Développeur C#", "Contoso", "Laval", "Développeur C++", "Contoso", "Laval")]
    [InlineData("Développeur .NET", "Contoso", "Laval", "Développeur .NET", "Fabrikam", "Laval")]
    [InlineData("Développeur .NET", "Contoso", "Laval", "Développeur .NET senior", "Contoso", "Laval")]
    [InlineData("Développeur .NET", "Contoso", "Laval", "Développeur .NET", "Contoso", "Joliette")]
    public void Correspond_DistingueDeuxOffresDifferentes(
        string titreA, string entrepriseA, string? lieuA, string titreB, string entrepriseB, string? lieuB)
    {
        var a = SignatureOffre.Calculer(titreA, entrepriseA, lieuA)!;
        var b = SignatureOffre.Calculer(titreB, entrepriseB, lieuB)!;

        Assert.False(a.Correspond(b));
    }

    [Theory]
    [InlineData("Développeur .NET", "Entreprise non précisée")]
    [InlineData("Développeur .NET", "")]
    [InlineData("(H/F)", "Contoso")]
    public void Calculer_SansEmployeurNiIntituleUtilisables_RetourneNull(string titre, string entreprise) =>
        Assert.Null(SignatureOffre.Calculer(titre, entreprise, "Laval"));
}
