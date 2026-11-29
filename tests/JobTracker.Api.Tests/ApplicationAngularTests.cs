using System.Net;

namespace JobTracker.Api.Tests;

/// <summary>
/// Tests d'intégration du déploiement unique : l'API sert l'application Angular (<c>wwwroot</c>) sans que le
/// repli vers <c>index.html</c> n'avale les routes de l'API ni le point de santé.
/// </summary>
public sealed class ApplicationAngularTests(FabriqueApiAvecFrontend fabrique) : IClassFixture<FabriqueApiAvecFrontend>
{
    [Fact]
    public async Task RouteApiInconnue_Retourne404SansHtml()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.NotEqual("text/html", reponse.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(FabriqueApiAvecFrontend.MarqueurIndex, await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_Retourne200EnJson()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal("application/json", reponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"ok\"", await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RouteApiProtegee_SansJeton_Retourne401()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/api/candidatures");

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task RouteApi_MethodeNonPriseEnCharge_Retourne405()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.PutAsync("/api/auth/connexion", content: null);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, reponse.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/candidatures")]
    [InlineData("/candidatures/3f2504e0-4f89-11d3-9a0c-0305e82c3301")]
    public async Task RouteDuClient_RetourneIndexHtmlSansCache(string chemin)
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync(chemin);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal("text/html", reponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains(FabriqueApiAvecFrontend.MarqueurIndex, await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RouteDuClient_IndexHtmlNestPasMisEnCache()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/candidatures");

        Assert.Contains("no-cache", reponse.Headers.CacheControl?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task FichierStatique_EstServi()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/main-TEST.js");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal(FabriqueApiAvecFrontend.ContenuScript, await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task FichierStatiqueAbsent_Retourne404SansHtml()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/absent-XYZ.js");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.DoesNotContain(FabriqueApiAvecFrontend.MarqueurIndex, await reponse.Content.ReadAsStringAsync());
    }
}

/// <summary>
/// Sans <c>wwwroot</c> (développement avec <c>ng serve</c>, tests habituels) : aucun repli HTML, l'API
/// répond comme avant.
/// </summary>
public sealed class SansApplicationAngularTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task RouteApiInconnue_Retourne404()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    [Fact]
    public async Task RouteDuClient_Retourne404()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/candidatures");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
