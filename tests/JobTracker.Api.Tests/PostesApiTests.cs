using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Recherche de postes au Canada (offres d'exemple).</summary>
public sealed class PostesApiTests
{
    [Fact]
    public async Task Cherche_dans_tout_le_pays()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var resultat = await client.GetFromJsonAsync<JsonElement>("/api/postes?motsCles=.net");

        Assert.Contains(resultat.GetProperty("postes").EnumerateArray(), p => p.GetProperty("province").GetString() == "QC");
        Assert.Equal(".net", resultat.GetProperty("motsCles")[0].GetString());
    }

    [Fact]
    public async Task Refuse_une_recherche_sans_critere_ou_sans_connexion()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/postes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fabrique.CreerClient().GetAsync("/api/postes?motsCles=a")).StatusCode);
    }
}
