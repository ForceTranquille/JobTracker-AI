using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Offres de la fonction publique : ajout, évaluation selon les diplômes, statut et suppression.</summary>
public sealed class FonctionPubliqueApiTests
{
    private const string Route = "/api/fonction-publique/offres";

    [Fact]
    public async Task Une_offre_devient_admissible_quand_le_diplome_est_ajoute()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var creation = await client.PostAsJsonAsync(Route, new
        {
            titre = "Technicienne ou technicien en informatique",
            organisme = "Revenu Québec",
            codeCorps = "technicien-informatique",
            lieu = "Montréal",
            url = "https://emplois.carrieres.gouv.qc.ca/offre/12345",
        });
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var offre = await creation.Content.ReadFromJsonAsync<JsonElement>();
        var id = offre.GetProperty("id").GetGuid();
        Assert.Equal("AVerifier", offre.GetProperty("verdict").GetString());

        await client.PostAsJsonAsync("/api/profil/diplomes", new
        {
            titre = "AEC Analyste-programmeur",
            etablissement = "Collège de Bois-de-Boulogne",
            pays = "Canada",
            anneeObtention = 2020,
            niveau = "Aec",
        });

        var liste = await client.GetFromJsonAsync<JsonElement>(Route);
        var premiere = liste.GetProperty("offres")[0];
        Assert.Equal("Admissible", premiere.GetProperty("verdict").GetString());
        Assert.Equal("Aec", liste.GetProperty("niveauReconnu").GetString());
        Assert.True(liste.GetProperty("corps").GetArrayLength() > 3);

        var statut = await client.PutAsJsonAsync($"{Route}/{id}/statut", new { statut = "CandidatureEnvoyee" });
        Assert.Equal(HttpStatusCode.OK, statut.StatusCode);
        Assert.Equal("CandidatureEnvoyee", (await statut.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("statut").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Route}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{Route}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Une_offre_invalide_est_refusee()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsJsonAsync(Route, new { titre = "", organisme = "", codeCorps = "pompier" });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Les_offres_exigent_une_connexion()
    {
        using var fabrique = new FabriqueApi();

        Assert.Equal(HttpStatusCode.Unauthorized, (await fabrique.CreerClient().GetAsync(Route)).StatusCode);
    }
}

/// <summary>Importation d'une alerte courriel d'Emplois en ligne.</summary>
public sealed class AlerteCourrielApiTests
{
    [Fact]
    public async Task Le_texte_colle_d_une_alerte_ajoute_les_offres()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var texte = "Technicienne ou technicien en informatique\nhttps://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/424242\nRevenu Québec\n";

        var reponse = await client.PostAsync("/api/fonction-publique/alertes", new MultipartFormDataContent { { new StringContent(texte), "texte" } });

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var resultat = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, resultat.GetProperty("ajoutees").GetArrayLength());
        Assert.Equal("AlerteCourriel", resultat.GetProperty("ajoutees")[0].GetProperty("source").GetString());
    }

    [Fact]
    public async Task Une_alerte_vide_est_refusee()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsync("/api/fonction-publique/alertes", new MultipartFormDataContent { { new StringContent(" "), "texte" } });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }
}
