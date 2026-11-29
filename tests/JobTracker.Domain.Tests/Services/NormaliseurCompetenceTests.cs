using JobTracker.Domain.Services;

namespace JobTracker.Domain.Tests.Services;

public class NormaliseurCompetenceTests
{
    [Theory]
    [InlineData("c sharp", "c#")]
    [InlineData("CSharp", "c#")]
    [InlineData("C#", "c#")]
    [InlineData("C# 12", "c#")]
    [InlineData("ASP.NET Core", ".net")]
    [InlineData(".NET 8", ".net")]
    [InlineData("dotnet", ".net")]
    [InlineData("MS SQL", "sql server")]
    [InlineData("Angular 17", "angular")]
    [InlineData("AngularJS", "angular")]
    [InlineData("  Entity   Framework  Core ", "entity framework")]
    [InlineData("EF Core 8", "entity framework")]
    [InlineData("k8s", "kubernetes")]
    [InlineData("Postgres", "postgresql")]
    public void Normaliser_RetourneLaFormeCanonique(string nom, string attendu)
    {
        Assert.Equal(attendu, NormaliseurCompetence.Normaliser(nom));
    }

    [Fact]
    public void Normaliser_RetireLesAccents()
    {
        Assert.Equal("developpement agile", NormaliseurCompetence.Normaliser("Développement Agile"));
    }

    [Theory]
    [InlineData("EC2", "ec2")]
    [InlineData("HTML5", "html5")]
    [InlineData("R 4", "r 4")]
    public void Normaliser_NeRetirePasUneVersionCollee_NiNeVideLeNom(string nom, string attendu)
    {
        Assert.Equal(attendu, NormaliseurCompetence.Normaliser(nom));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normaliser_NomVide_RetourneChaineVide(string? nom)
    {
        Assert.Equal(string.Empty, NormaliseurCompetence.Normaliser(nom));
    }
}
