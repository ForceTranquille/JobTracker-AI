using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>
/// Tests d'intégration de l'étape 9 avec la source d'offres d'exemple et l'IA factice : collecte, dédoublonnage,
/// tri par score, ajout aux candidatures et ignorer / restaurer.
/// </summary>
/// <remarks>
/// Chaque test crée sa propre fabrique (base vierge) : les résultats d'une collecte dépendent de l'état de la base.
/// </remarks>
public sealed class OffresSuggereesApiTests
{
    [Fact]
    public async Task Actualiser_EnregistreDesOffresPuisNeLesRecollectePas()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var premiere = await ActualiserAsync(client);
        Assert.Equal("Exemple", premiere.GetProperty("fournisseur").GetString());
        Assert.True(premiere.GetProperty("nouvelles").GetInt32() > 0);
        Assert.True(premiere.GetProperty("trouvees").GetInt32() >= premiere.GetProperty("nouvelles").GetInt32());
        Assert.Equal(36, premiere.GetProperty("recherches").GetInt32()); // 4 mots-clés × 9 villes
        Assert.Equal(0, premiere.GetProperty("erreurs").GetArrayLength());

        var seconde = await ActualiserAsync(client);
        Assert.Equal(0, seconde.GetProperty("nouvelles").GetInt32());

        var resume = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees/resume"));
        Assert.Equal("Exemple", resume.GetProperty("fournisseur").GetString());
        Assert.Equal(premiere.GetProperty("nouvelles").GetInt32(), resume.GetProperty("nombreNouvelles").GetInt32());
    }

    [Fact]
    public async Task Lister_TrieParScoreDecroissant()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        await CreerProfilAsync(client);
        await ActualiserAsync(client);

        var reponse = await client.GetAsync("/api/offres-suggerees");
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var offres = (await LireJsonAsync(reponse)).EnumerateArray().ToList();

        Assert.NotEmpty(offres);
        Assert.All(offres, o => Assert.Equal("Nouvelle", o.GetProperty("statut").GetString()));
        Assert.All(offres, o => Assert.Equal("Exemple", o.GetProperty("source").GetString()));
        var scores = offres.Select(o => o.GetProperty("score").GetProperty("valeur").GetInt32()).ToList();
        Assert.Equal(scores.OrderByDescending(s => s), scores);
        Assert.Contains(offres, o => o.GetProperty("competences").GetArrayLength() > 0);

        var filtrees = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees?scoreMin=60"));
        Assert.All(filtrees.EnumerateArray(), o => Assert.True(o.GetProperty("score").GetProperty("valeur").GetInt32() >= 60));
        Assert.True(filtrees.GetArrayLength() <= offres.Count);
    }

    [Fact]
    public async Task Ajouter_CreeUneCandidatureBrouillonAvecScore_PuisRefuseUnSecondAjout()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        await CreerProfilAsync(client);
        await ActualiserAsync(client);
        var id = await PremiereOffreAsync(client);

        var ajout = await client.PostAsync($"/api/offres-suggerees/{id}/ajouter", null);
        Assert.Equal(HttpStatusCode.Created, ajout.StatusCode);
        Assert.NotNull(ajout.Headers.Location);
        var corps = await LireJsonAsync(ajout);
        var candidatureId = corps.GetProperty("candidatureId").GetGuid();
        var offreEmploiId = corps.GetProperty("offreEmploiId").GetGuid();
        Assert.EndsWith($"/api/candidatures/{candidatureId}", ajout.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        var candidature = await LireJsonAsync(await client.GetAsync($"/api/candidatures/{candidatureId}"));
        Assert.Equal("Brouillon", candidature.GetProperty("statut").GetString());
        Assert.Equal(offreEmploiId, candidature.GetProperty("offreEmploiId").GetGuid());
        Assert.Equal(JsonValueKind.Object, candidature.GetProperty("score").ValueKind);
        Assert.Contains("offres suggérées", candidature.GetProperty("notes").GetString(), StringComparison.Ordinal);

        var offre = await LireJsonAsync(await client.GetAsync($"/api/offres-emploi/{offreEmploiId}"));
        Assert.Contains("Source : Exemple", offre.GetProperty("description").GetString(), StringComparison.Ordinal);
        Assert.True(offre.GetProperty("competences").GetArrayLength() > 0);

        var ajoutees = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees?statut=Ajoutee"));
        var ajoutee = Assert.Single(ajoutees.EnumerateArray().ToList());
        Assert.Equal(candidatureId, ajoutee.GetProperty("candidatureId").GetGuid());

        var secondAjout = await client.PostAsync($"/api/offres-suggerees/{id}/ajouter", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, secondAjout.StatusCode);
        Assert.Equal("application/problem+json", secondAjout.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task IgnorerPuisRestaurer_DeplaceLOffreEntreLesListes()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        await ActualiserAsync(client);
        var id = await PremiereOffreAsync(client);

        var ignorer = await client.PostAsync($"/api/offres-suggerees/{id}/ignorer", null);
        Assert.Equal(HttpStatusCode.NoContent, ignorer.StatusCode);

        var nouvelles = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees?statut=Nouvelle"));
        Assert.DoesNotContain(nouvelles.EnumerateArray(), o => o.GetProperty("id").GetGuid() == id);
        var ignorees = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees?statut=Ignoree"));
        Assert.Contains(ignorees.EnumerateArray(), o => o.GetProperty("id").GetGuid() == id);

        var restaurer = await client.PostAsync($"/api/offres-suggerees/{id}/restaurer", null);
        Assert.Equal(HttpStatusCode.NoContent, restaurer.StatusCode);
        nouvelles = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees"));
        Assert.Contains(nouvelles.EnumerateArray(), o => o.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Routes_OffreInconnueOuSansJeton_Retournent404Et401()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var inconnue = await client.PostAsync($"/api/offres-suggerees/{Guid.NewGuid()}/ignorer", null);
        Assert.Equal(HttpStatusCode.NotFound, inconnue.StatusCode);

        var statutInvalide = await client.GetAsync("/api/offres-suggerees?scoreMin=-5");
        Assert.Equal(HttpStatusCode.BadRequest, statutInvalide.StatusCode);

        var anonyme = await fabrique.CreerClient().PostAsync("/api/offres-suggerees/actualiser", null);
        Assert.Equal(HttpStatusCode.Unauthorized, anonyme.StatusCode);
    }

    private static async Task<JsonElement> ActualiserAsync(HttpClient client)
    {
        var reponse = await client.PostAsync("/api/offres-suggerees/actualiser", null);
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        return await LireJsonAsync(reponse);
    }

    private static async Task CreerProfilAsync(HttpClient client)
    {
        var reponse = await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Test Utilisateur",
            titre = "Développeur full stack .NET",
            resumeCv = "Cinq ans de développement C# et Angular.",
            anneesExperience = 5,
            competences = new[]
            {
                new { nom = "C#", anneesExperience = 5 },
                new { nom = "Angular", anneesExperience = 3 },
                new { nom = "SQL Server", anneesExperience = 4 },
            },
        });
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
    }

    private static async Task<Guid> PremiereOffreAsync(HttpClient client)
    {
        var liste = await LireJsonAsync(await client.GetAsync("/api/offres-suggerees"));
        return liste.EnumerateArray().First().GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> LireJsonAsync(HttpResponseMessage reponse)
    {
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }
}
