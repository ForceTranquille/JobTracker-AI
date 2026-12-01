using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Radar d'embauche : recherche (offres d'exemple), codes CNP et favoris.</summary>
public sealed class RadarApiTests
{
    [Fact]
    public async Task Parcours_complet_du_radar()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var codes = await client.GetFromJsonAsync<JsonElement>("/api/radar/cnp");
        Assert.Contains(codes.EnumerateArray(), c => c.GetProperty("code").GetString() == "21232");

        // Sans clé Adzuna, la source est celle des offres d'exemple : des entreprises sont trouvées.
        var reponse = await client.PostAsJsonAsync("/api/radar/recherche", new { lieu = "", pays = "ca", secteur = (string?)null, codeCnp = (string?)null });
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var recherche = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        var premiere = recherche.GetProperty("entreprises")[0];
        var nom = premiere.GetProperty("nom").GetString()!;
        Assert.True(premiere.GetProperty("nombreOffres").GetInt32() > 0);
        Assert.Equal(JsonValueKind.Null, premiere.GetProperty("favoriId").ValueKind);

        // Mise sous le radar, puis fiche complétée.
        var ajout = await client.PostAsJsonAsync("/api/radar/favoris", new { nom, ville = "Laval", secteur = "Finance", offresActives = 2 });
        Assert.Equal(HttpStatusCode.OK, ajout.StatusCode);
        var id = (await ajout.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var modification = await client.PutAsJsonAsync($"/api/radar/favoris/{id}", new
        {
            statut = "CandidatureEnvoyee",
            ville = "Laval",
            secteur = "Finance",
            siteCarrieres = "https://exemple.test/carrieres",
            contactNom = "Julie Roy",
            contactPoste = "Recruteuse TI",
            contactCourriel = "julie.roy@exemple.test",
            contactLinkedIn = "https://www.linkedin.com/in/julie-roy",
            notes = "Relancer lundi.",
        });
        Assert.Equal(HttpStatusCode.NoContent, modification.StatusCode);

        var favoris = await client.GetFromJsonAsync<JsonElement>("/api/radar/favoris");
        var favori = favoris.EnumerateArray().Single();
        Assert.Equal("CandidatureEnvoyee", favori.GetProperty("statut").GetString());
        Assert.Equal("Julie Roy", favori.GetProperty("contactNom").GetString());

        // Une nouvelle recherche retrouve le favori et le signale.
        var nouvelle = await (await client.PostAsJsonAsync("/api/radar/recherche", new { pays = "ca" })).Content.ReadFromJsonAsync<JsonElement>();
        var retrouvee = nouvelle.GetProperty("entreprises").EnumerateArray().Single(e => e.GetProperty("nom").GetString() == nom);
        Assert.Equal(id, retrouvee.GetProperty("favoriId").GetGuid());
        Assert.Equal("CandidatureEnvoyee", retrouvee.GetProperty("statut").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/radar/favoris/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/radar/favoris/{id}")).StatusCode);
    }

    [Fact]
    public async Task Un_code_cnp_inconnu_est_refuse()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsJsonAsync("/api/radar/recherche", new { codeCnp = "99999" });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_courriel_invalide_est_refuse()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var id = (await (await client.PostAsJsonAsync("/api/radar/favoris", new { nom = "Mirego" })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        var reponse = await client.PutAsJsonAsync($"/api/radar/favoris/{id}", new { statut = "AContacter", contactCourriel = "pas-un-courriel" });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Le_radar_exige_d_etre_connecte()
    {
        using var fabrique = new FabriqueApi();
        var client = fabrique.CreerClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/radar/favoris")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/radar/recherche", new { })).StatusCode);
    }
}
