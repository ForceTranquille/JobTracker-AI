using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>
/// Tests d'intégration du parcours principal (entreprise → offre → candidature → statut)
/// et de la traduction des erreurs en codes HTTP (400, 404, 422).
/// </summary>
public sealed class CandidaturesApiTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task ParcoursComplet_CreerPuisPostuler_StatutPostulee()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var candidatureId = await CreerCandidatureAsync(client);

        var changement = await client.PutAsJsonAsync(
            $"/api/candidatures/{candidatureId}/statut",
            new { nouveauStatut = "Postulee", commentaire = "CV envoyé" });
        Assert.Equal(HttpStatusCode.NoContent, changement.StatusCode);

        var lecture = await client.GetAsync($"/api/candidatures/{candidatureId}");
        Assert.Equal(HttpStatusCode.OK, lecture.StatusCode);
        using var json = JsonDocument.Parse(await lecture.Content.ReadAsStringAsync());
        Assert.Equal("Postulee", json.RootElement.GetProperty("statut").GetString());
        Assert.Equal(JsonValueKind.String, json.RootElement.GetProperty("dateCandidature").ValueKind);
    }

    [Fact]
    public async Task ChangerStatut_TransitionInterdite_Retourne422ProblemDetails()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();
        var candidatureId = await CreerCandidatureAsync(client);

        var reponse = await client.PutAsJsonAsync(
            $"/api/candidatures/{candidatureId}/statut",
            new { nouveauStatut = "Entrevue" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        Assert.Equal(422, json.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task CreerEntreprise_NomVide_Retourne400AvecErreurs()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsJsonAsync("/api/entreprises", new { nom = "" });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        var erreurs = json.RootElement.GetProperty("errors");
        Assert.Equal(JsonValueKind.Object, erreurs.ValueKind);
        Assert.True(erreurs.TryGetProperty("Nom", out _));
    }

    [Fact]
    public async Task ObtenirCandidature_Inconnue_Retourne404()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.GetAsync($"/api/candidatures/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ObtenirProfil_AucunProfil_PuisCreation_Retourne404Puis200()
    {
        var client = await fabrique.CreerClientAuthentifieAsync();

        // La fabrique est partagée par les tests de la classe : aucun autre test ne crée de profil.
        var avant = await client.GetAsync("/api/profil");
        Assert.Equal(HttpStatusCode.NotFound, avant.StatusCode);

        var creation = await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Test Utilisateur",
            titre = "Développeur",
            resumeCv = "Développeur .NET.",
            anneesExperience = 3,
        });
        Assert.Equal(HttpStatusCode.OK, creation.StatusCode);

        var apres = await client.GetAsync("/api/profil");
        Assert.Equal(HttpStatusCode.OK, apres.StatusCode);
    }

    private static async Task<Guid> CreerCandidatureAsync(HttpClient client)
    {
        var entreprise = await client.PostAsJsonAsync("/api/entreprises", new { nom = "Acme", ville = "Montréal" });
        Assert.Equal(HttpStatusCode.Created, entreprise.StatusCode);
        Assert.NotNull(entreprise.Headers.Location);
        var entrepriseId = await LireIdAsync(entreprise);

        var offre = await client.PostAsJsonAsync("/api/offres-emploi", new
        {
            titre = "Développeur .NET",
            description = "Développement d'API ASP.NET Core.",
            entrepriseId,
            typeEmploi = "TempsPlein",
            modeTravail = "Hybride",
        });
        Assert.Equal(HttpStatusCode.Created, offre.StatusCode);
        var offreId = await LireIdAsync(offre);

        var candidature = await client.PostAsJsonAsync("/api/candidatures", new { offreEmploiId = offreId });
        Assert.Equal(HttpStatusCode.Created, candidature.StatusCode);
        return await LireIdAsync(candidature);
    }

    private static async Task<Guid> LireIdAsync(HttpResponseMessage reponse)
    {
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }
}
