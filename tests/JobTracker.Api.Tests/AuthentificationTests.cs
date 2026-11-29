using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>
/// Tests d'intégration de l'authentification (point de santé anonyme, routes protégées, connexion).
/// </summary>
public sealed class AuthentificationTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task Health_SansJeton_Retourne200()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
    }

    [Fact]
    public async Task ListerCandidatures_SansJeton_Retourne401()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/api/candidatures");

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Connexion_MauvaisMotDePasse_Retourne401()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { nomUtilisateur = FabriqueApi.NomUtilisateur, motDePasse = "mauvais" });

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Connexion_MauvaisNomUtilisateur_Retourne401()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { nomUtilisateur = "inconnu", motDePasse = FabriqueApi.MotDePasse });

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Connexion_IdentifiantsValides_RetourneJeton()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { nomUtilisateur = FabriqueApi.NomUtilisateur, motDePasse = FabriqueApi.MotDePasse });

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("jeton").GetString()));
        Assert.True(json.RootElement.GetProperty("expireLeUtc").GetDateTimeOffset() > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task ListerCandidatures_AvecJeton_Retourne200()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.GetAsync("/api/candidatures");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
    }
}
