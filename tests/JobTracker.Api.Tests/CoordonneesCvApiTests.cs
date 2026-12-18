using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>
/// Coordonnées du profil : enregistrées avec le profil, relues telles quelles, puis placées sous le titre du CV
/// adapté (service d'IA factice).
/// </summary>
public sealed class CoordonneesCvApiTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task ProfilAvecCoordonnees_CvAdapteLesAfficheSousLeTitre()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var profil = await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Test Utilisateur",
            titre = "Développeur .NET",
            resumeCv = "Cinq ans de développement C#.",
            anneesExperience = 5,
            competences = new[] { new { nom = "C#", anneesExperience = 5 } },
            coordonnees = new
            {
                courriel = "test@exemple.com",
                telephone = "514 555-0123",
                localite = "Sainte-Julienne, QC",
                linkedIn = "https://www.linkedin.com/in/test-utilisateur/",
                siteWeb = "https://github.com/test",
            },
        });
        Assert.Equal(HttpStatusCode.OK, profil.StatusCode);

        using (var json = JsonDocument.Parse(await client.GetStringAsync("/api/profil")))
        {
            var coordonnees = json.RootElement.GetProperty("coordonnees");
            Assert.Equal("test@exemple.com", coordonnees.GetProperty("courriel").GetString());
            Assert.Equal("514 555-0123", coordonnees.GetProperty("telephone").GetString());
            Assert.Equal("https://github.com/test", coordonnees.GetProperty("siteWeb").GetString());
        }

        var entreprise = await client.PostAsJsonAsync("/api/entreprises", new { nom = "Acme", ville = "Laval" });
        var entrepriseId = await LireIdAsync(entreprise);
        var offre = await client.PostAsJsonAsync("/api/offres-emploi", new
        {
            titre = "Développeur C#",
            description = "Développement d'API en C#.",
            entrepriseId,
        });
        var candidature = await client.PostAsJsonAsync(
            "/api/candidatures",
            new { offreEmploiId = await LireIdAsync(offre) });
        var candidatureId = await LireIdAsync(candidature);

        var reponse = await client.PostAsync($"/api/candidatures/{candidatureId}/cv-adapte", null);
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);

        using var cv = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        var lignes = cv.RootElement.GetProperty("cv").GetString()!.Split('\n');
        var indexNom = Array.FindIndex(lignes, l => l.StartsWith("# ", StringComparison.Ordinal));
        Assert.True(indexNom >= 0);
        Assert.Equal(
            "> Sainte-Julienne, QC · test@exemple.com · 514 555-0123 · linkedin.com/in/test-utilisateur · github.com/test",
            lignes[indexNom + 2]);
    }

    [Fact]
    public async Task ProfilAvecLienLinkedInSansHttps_Retourne400()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Test Utilisateur",
            titre = "Développeur .NET",
            resumeCv = "CV.",
            anneesExperience = 1,
            coordonnees = new { linkedIn = "linkedin.com/in/test" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    private static async Task<Guid> LireIdAsync(HttpResponseMessage reponse)
    {
        Assert.True(reponse.IsSuccessStatusCode, await reponse.Content.ReadAsStringAsync());
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }
}
