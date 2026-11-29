using JobTracker.Domain.Services;

namespace JobTracker.Domain.Tests.Services;

public class SimilariteCosinusTests
{
    [Fact]
    public void Trigrammes_BordeLeTexteDEspaces()
    {
        var trigrammes = SimilariteCosinus.Trigrammes("java");

        Assert.Equal(4, trigrammes.Count);
        Assert.Contains(" ja", trigrammes.Keys);
        Assert.Contains("va ", trigrammes.Keys);
    }

    [Fact]
    public void Calculer_NomsIdentiques_Retourne1()
    {
        Assert.Equal(1d, SimilariteCosinus.Calculer("Kubernetes", "kubernetes"));
    }

    [Fact]
    public void Calculer_AucunTrigrammeCommun_Retourne0()
    {
        Assert.Equal(0d, SimilariteCosinus.Calculer("abc", "xyz"));
    }

    [Fact]
    public void Calculer_NomVide_Retourne0()
    {
        Assert.Equal(0d, SimilariteCosinus.Calculer("", "C#"));
    }

    [Fact]
    public void Calculer_EstSymetrique()
    {
        Assert.Equal(
            SimilariteCosinus.Calculer("Docker", "Docker Compose"),
            SimilariteCosinus.Calculer("Docker Compose", "Docker"),
            precision: 10);
    }

    [Fact]
    public void Calculer_PostgreSqlEtPostgres_SimilariteElevee()
    {
        Assert.True(SimilariteCosinus.Calculer("PostgreSQL", "Postgres") >= ComparateurCompetences.SeuilCorrespondance);
    }

    [Fact]
    public void Calculer_JavaEtJavaScript_SousLeSeuil()
    {
        // 3 trigrammes communs sur 4 et 10 : 3 / (√4 × √10) ≈ 0,474.
        Assert.Equal(3 / Math.Sqrt(40), SimilariteCosinus.Calculer("Java", "JavaScript"), precision: 10);
        Assert.False(ComparateurCompetences.Correspond("Java", "JavaScript"));
    }

    [Fact]
    public void Calculer_PetiteVariation_AuDessusDuSeuil()
    {
        // 11 trigrammes communs sur 12 et 13 : 11 / √156 ≈ 0,88.
        Assert.Equal(11 / Math.Sqrt(156), SimilariteCosinus.Calculer("Microservice", "Microservices"), precision: 10);
        Assert.True(ComparateurCompetences.Correspond("Microservice", "Microservices"));
    }
}
