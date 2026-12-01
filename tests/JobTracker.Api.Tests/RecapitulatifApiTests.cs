using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Récapitulatif du jour : consultation, envoi sans canal configuré, et prochaine étape du radar.</summary>
public sealed class RecapitulatifApiTests
{
    [Fact]
    public async Task Le_recapitulatif_reprend_une_etape_du_radar_arrivee_a_echeance()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var favori = await (await client.PostAsJsonAsync("/api/radar/favoris", new { nom = "CGI" })).Content.ReadFromJsonAsync<JsonElement>();
        var hier = DateOnly.FromDateTime(DateTime.Now.AddDays(-1)).ToString("yyyy-MM-dd");
        await client.PutAsJsonAsync($"/api/radar/favoris/{favori.GetProperty("id").GetGuid()}/prochaine-etape", new { action = "Relancer Julie", le = hier });

        var recap = await client.GetFromJsonAsync<JsonElement>("/api/recapitulatif");

        var etape = recap.GetProperty("etapesRadar").EnumerateArray().Single();
        Assert.Equal("Relancer Julie", etape.GetProperty("action").GetString());
        Assert.Equal(1, etape.GetProperty("joursDeRetard").GetInt32());
        Assert.False(recap.GetProperty("estVide").GetBoolean());
    }

    [Fact]
    public async Task Envoyer_sans_canal_explique_quoi_configurer()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsync("/api/recapitulatif/envoyer", content: null);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var json = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.GetProperty("envoye").GetBoolean());
        Assert.Contains("Aucun canal", json.GetProperty("raison").GetString());
    }

    [Fact]
    public async Task Le_recapitulatif_exige_d_etre_connecte()
    {
        using var fabrique = new FabriqueApi();

        Assert.Equal(HttpStatusCode.Unauthorized, (await fabrique.CreateClient().GetAsync("/api/recapitulatif")).StatusCode);
    }
}
