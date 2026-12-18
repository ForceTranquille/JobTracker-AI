using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Modification d'une offre d'emploi : PUT /api/offres-emploi/{id}.</summary>
public sealed class ModificationOffreApiTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task Modifier_SansCompetences_RemplaceLesChampsEtGardeLesCompetences()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();
        var entrepriseId = await LireIdAsync(await client.PostAsJsonAsync("/api/entreprises", new { nom = "Acme" }));
        var autreEntrepriseId = await LireIdAsync(await client.PostAsJsonAsync("/api/entreprises", new { nom = "Globex" }));
        var offreId = await LireIdAsync(await client.PostAsJsonAsync("/api/offres-emploi", new
        {
            titre = "Développeur",
            description = "Texte initial.",
            entrepriseId,
            url = "https://exemple.com/offre/1",
            competences = new[] { new { nom = "C#", importance = "Obligatoire", anneesMinimum = 3 } },
        }));

        var reponse = await client.PutAsJsonAsync($"/api/offres-emploi/{offreId}", new
        {
            titre = "Développeur .NET/C# – Télétravail hybride",
            description = "Texte corrigé.",
            entrepriseId = autreEntrepriseId,
            typeEmploi = "Contrat",
            modeTravail = "Hybride",
            localisation = "Montréal, QC",
            salaire = new { minimum = 70000, maximum = 85000, devise = "CAD" },
            datePublication = "2026-12-17",
        });

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        using var json = JsonDocument.Parse(await client.GetStringAsync($"/api/offres-emploi/{offreId}"));
        var offre = json.RootElement;
        Assert.Equal("Développeur .NET/C# – Télétravail hybride", offre.GetProperty("titre").GetString());
        Assert.Equal(autreEntrepriseId, offre.GetProperty("entrepriseId").GetGuid());
        Assert.Equal("Contrat", offre.GetProperty("typeEmploi").GetString());
        Assert.Equal(JsonValueKind.Null, offre.GetProperty("url").ValueKind);
        Assert.Equal("2026-12-17", offre.GetProperty("datePublication").GetString());
        Assert.Equal(85000, offre.GetProperty("salaire").GetProperty("maximum").GetDecimal());
        Assert.Equal("C#", offre.GetProperty("competences")[0].GetProperty("nom").GetString());
    }

    [Fact]
    public async Task ModifierLesCompetences_RecalculeLeScoreDeLaCandidature()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();
        var profil = await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Test Utilisateur",
            titre = "Développeur .NET",
            resumeCv = "CV.",
            anneesExperience = 3,
            competences = new[] { new { nom = "C#", anneesExperience = 3 } },
        });
        Assert.Equal(HttpStatusCode.OK, profil.StatusCode);
        var entrepriseId = await LireIdAsync(await client.PostAsJsonAsync("/api/entreprises", new { nom = "Initech" }));
        var offreId = await LireIdAsync(await client.PostAsJsonAsync("/api/offres-emploi", new
        {
            titre = "Développeur",
            description = "Texte.",
            entrepriseId,
            competences = new[] { new { nom = "Java", importance = "Obligatoire", anneesMinimum = (int?)null } },
        }));
        var candidatureId = await LireIdAsync(await client.PostAsJsonAsync("/api/candidatures", new { offreEmploiId = offreId }));
        using (var avant = JsonDocument.Parse(await (await client.PostAsync($"/api/candidatures/{candidatureId}/score", null)).Content.ReadAsStringAsync()))
        {
            Assert.True(avant.RootElement.GetProperty("valeur").GetInt32() < 100);
        }

        var reponse = await client.PutAsJsonAsync($"/api/offres-emploi/{offreId}", new
        {
            titre = "Développeur",
            description = "Texte.",
            entrepriseId,
            competences = new[] { new { nom = "C#", importance = "Obligatoire", anneesMinimum = (int?)null } },
        });
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);

        using var candidature = JsonDocument.Parse(await client.GetStringAsync($"/api/candidatures/{candidatureId}"));
        Assert.Equal(100, candidature.RootElement.GetProperty("score").GetProperty("valeur").GetInt32());
    }

    [Fact]
    public async Task Modifier_OffreInconnue_Retourne404()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsJsonAsync($"/api/offres-emploi/{Guid.NewGuid()}", new
        {
            titre = "Titre",
            description = "Description",
            entrepriseId = Guid.NewGuid(),
        });

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    [Fact]
    public async Task Modifier_TitreVide_Retourne400()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsJsonAsync($"/api/offres-emploi/{Guid.NewGuid()}", new
        {
            titre = "",
            description = "Description",
            entrepriseId = Guid.NewGuid(),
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
