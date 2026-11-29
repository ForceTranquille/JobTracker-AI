using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>
/// Tests d'intégration de l'étape 6 avec le service d'IA factice : analyse d'offre, score de correspondance,
/// lettre de motivation et compétences à apprendre.
/// </summary>
public sealed class ScoreCorrespondanceApiTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task ParcoursComplet_AnalyseScoreLettreEtCompetencesAApprendre()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var entreprise = await client.PostAsJsonAsync("/api/entreprises", new { nom = "Acme", ville = "Laval" });
        Assert.Equal(HttpStatusCode.Created, entreprise.StatusCode);
        var entrepriseId = await LireIdAsync(entreprise);

        var offre = await client.PostAsJsonAsync("/api/offres-emploi", new
        {
            titre = "Développeur Full Stack",
            description = "Nous cherchons un développeur C# et Angular, avec une expérience de SQL Server.",
            entrepriseId,
        });
        Assert.Equal(HttpStatusCode.Created, offre.StatusCode);
        var offreId = await LireIdAsync(offre);

        var profil = await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Test Utilisateur",
            titre = "Développeur .NET",
            resumeCv = "Cinq ans de développement C#.",
            anneesExperience = 5,
            competences = new[] { new { nom = "C#", anneesExperience = 5 } },
        });
        Assert.Equal(HttpStatusCode.OK, profil.StatusCode);

        // 1. Analyse de l'offre : le service factice détecte les mots-clés de la description.
        var analyse = await client.PostAsync($"/api/offres-emploi/{offreId}/analyse", null);
        Assert.Equal(HttpStatusCode.OK, analyse.StatusCode);
        using (var json = JsonDocument.Parse(await analyse.Content.ReadAsStringAsync()))
        {
            var noms = json.RootElement.GetProperty("competences").EnumerateArray()
                .Select(c => c.GetProperty("nom").GetString())
                .ToList();
            Assert.NotEmpty(noms);
            Assert.Contains("C#", noms);
        }

        var candidature = await client.PostAsJsonAsync("/api/candidatures", new { offreEmploiId = offreId });
        Assert.Equal(HttpStatusCode.Created, candidature.StatusCode);
        var candidatureId = await LireIdAsync(candidature);

        // 2. Score de correspondance.
        var score = await client.PostAsync($"/api/candidatures/{candidatureId}/score", null);
        Assert.Equal(HttpStatusCode.OK, score.StatusCode);
        using (var json = JsonDocument.Parse(await score.Content.ReadAsStringAsync()))
        {
            Assert.InRange(json.RootElement.GetProperty("valeur").GetInt32(), 0, 100);
        }

        // 3. Lettre de motivation (corps facultatif : ton).
        var lettre = await client.PostAsJsonAsync(
            $"/api/candidatures/{candidatureId}/lettre-motivation",
            new { ton = "formel" });
        Assert.Equal(HttpStatusCode.OK, lettre.StatusCode);
        using (var json = JsonDocument.Parse(await lettre.Content.ReadAsStringAsync()))
        {
            Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("lettre").GetString()));
        }

        // 4. Compétences à apprendre : celles de l'offre absentes du profil.
        var competences = await client.GetAsync("/api/competences-a-apprendre");
        Assert.Equal(HttpStatusCode.OK, competences.StatusCode);
        using (var json = JsonDocument.Parse(await competences.Content.ReadAsStringAsync()))
        {
            var noms = json.RootElement.EnumerateArray()
                .Select(c => c.GetProperty("nom").GetString())
                .ToList();
            Assert.Contains("Angular", noms);
            Assert.DoesNotContain("C#", noms);
        }
    }

    [Fact]
    public async Task CalculerScore_CandidatureInconnue_Retourne404()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsync($"/api/candidatures/{Guid.NewGuid()}/score", null);

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    private static async Task<Guid> LireIdAsync(HttpResponseMessage reponse)
    {
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }
}
