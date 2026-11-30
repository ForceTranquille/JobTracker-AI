using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Alerte d'essai : sans canal configuré, l'API explique quoi renseigner.</summary>
public sealed class AlertesApiTests
{
    [Fact]
    public async Task Essai_sans_canal_configure_retourne_l_explication()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsync("/api/alertes/essai", content: null);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var json = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, json.GetProperty("canaux").GetArrayLength());
        Assert.Contains("Alertes:Courriel", json.GetProperty("erreurs")[0].GetString());
    }

    [Fact]
    public async Task Essai_exige_d_etre_connecte()
    {
        using var fabrique = new FabriqueApi();

        var reponse = await fabrique.CreateClient().PostAsync("/api/alertes/essai", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }
}
