using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>
/// Tests d'intégration de la capture d'une offre par l'extension de navigateur.
/// </summary>
public sealed class CaptureOffreApiTests
{
    private static readonly object Offre = new
    {
        titre = "Développeur full stack .NET / Angular",
        url = "https://ca.indeed.com/viewjob?jk=0a1b2c3d4e5f6071&from=serp",
        nomEntreprise = "Contoso",
        description = "Vous développerez des API ASP.NET Core en C# et des écrans Angular. SQL Server. Télétravail possible.",
        lieu = "Laval, QC",
    };

    [Fact]
    public async Task Capturer_EnregistrePuisRenvoieLOffreExistante()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var premiere = await client.PostAsJsonAsync("/api/offres-suggerees/capturer", Offre);
        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);
        var corps = await LireJsonAsync(premiere);
        Assert.False(corps.GetProperty("dejaCapturee").GetBoolean());
        var offre = corps.GetProperty("offre");
        Assert.Equal("Extension", offre.GetProperty("source").GetString());
        Assert.Equal("https://ca.indeed.com/viewjob?jk=0a1b2c3d4e5f6071", offre.GetProperty("url").GetString());
        Assert.Equal("Contoso", offre.GetProperty("nomEntreprise").GetString());
        Assert.Equal("Nouvelle", offre.GetProperty("statut").GetString());

        var seconde = await client.PostAsJsonAsync("/api/offres-suggerees/capturer", Offre);
        Assert.Equal(HttpStatusCode.OK, seconde.StatusCode);
        var corpsSecond = await LireJsonAsync(seconde);
        Assert.True(corpsSecond.GetProperty("dejaCapturee").GetBoolean());
        Assert.Equal(offre.GetProperty("id").GetGuid(), corpsSecond.GetProperty("offre").GetProperty("id").GetGuid());

        var liste = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees"));
        Assert.Single(liste.EnumerateArray(), o => o.GetProperty("source").GetString() == "Extension");
    }

    [Fact]
    public async Task Capturer_PuisAjouter_CreeUneCandidature()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var capture = await LireJsonAsync(await client.PostAsJsonAsync("/api/offres-suggerees/capturer", Offre));
        var id = capture.GetProperty("offre").GetProperty("id").GetGuid();

        var ajout = await client.PostAsync($"/api/offres-suggerees/{id}/ajouter", null);

        Assert.Equal(HttpStatusCode.Created, ajout.StatusCode);
    }

    [Fact]
    public async Task Capturer_AdresseInvalide_Retourne400()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsJsonAsync("/api/offres-suggerees/capturer", new { titre = "Dev", url = "pas-une-url" });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Capturer_SansJeton_Retourne401()
    {
        using var fabrique = new FabriqueApi();
        var client = fabrique.CreateClient();

        var reponse = await client.PostAsJsonAsync("/api/offres-suggerees/capturer", Offre);

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    private static async Task<JsonElement> LireJsonAsync(HttpResponseMessage reponse)
    {
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }
}
