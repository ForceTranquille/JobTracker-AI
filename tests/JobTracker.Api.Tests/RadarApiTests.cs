using System.Net;
using System.Net.Http.Json;
using System.Text;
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

/// <summary>Phase 2 du radar par l'API : chronologie, relations LinkedIn, courriel spontané et contrats publics.</summary>
public sealed class RadarSuiviApiTests
{
    private const string Export = "Notes:\nTexte\n\nFirst Name,Last Name,URL,Email Address,Company,Position,Connected On\nJulie,Roy,https://www.linkedin.com/in/julie,,CGI inc.,Recruteuse TI,12 Mar 2024\n";

    private static async Task<Guid> AjouterFavoriAsync(HttpClient client, string nom) =>
        (await (await client.PostAsJsonAsync("/api/radar/favoris", new { nom })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    [Fact]
    public async Task La_chronologie_garde_les_statuts_et_les_demarches()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var id = await AjouterFavoriAsync(client, "CGI");

        await client.PutAsJsonAsync($"/api/radar/favoris/{id}", new { statut = "Contactee" });
        var demarche = await client.PostAsJsonAsync($"/api/radar/favoris/{id}/demarches", new { etape = "Note", description = "Appel avec Julie" });
        Assert.Equal(HttpStatusCode.OK, demarche.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/radar/favoris/{id}/demarches", new { etape = "Note", description = "" })).StatusCode);
        // Date dans le futur : refusée par le domaine (règle métier, 422).
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsJsonAsync($"/api/radar/favoris/{id}/demarches", new { etape = "Entretien", survenuLeUtc = DateTime.UtcNow.AddDays(2) })).StatusCode);

        var favori = (await client.GetFromJsonAsync<JsonElement>("/api/radar/favoris")).EnumerateArray().Single();
        var evenements = favori.GetProperty("evenements").EnumerateArray().Select(e => e.GetProperty("description").GetString()).ToList();
        Assert.Equal(["Appel avec Julie", "À contacter → Contactée"], evenements);
    }

    [Fact]
    public async Task Un_entretien_fait_avancer_le_statut_et_la_prochaine_etape_est_gardee()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var id = await AjouterFavoriAsync(client, "Mirego");

        var reponse = await client.PostAsJsonAsync($"/api/radar/favoris/{id}/demarches", new { etape = "Entretien", description = "Avec Julie" });
        var favori = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("EnDiscussion", favori.GetProperty("statut").GetString());
        var entretien = favori.GetProperty("evenements").EnumerateArray().Single(e => e.GetProperty("etape").GetString() == "Entretien");

        var prevue = await client.PutAsJsonAsync($"/api/radar/favoris/{id}/prochaine-etape", new { action = "Envoyer un remerciement", le = "2026-12-08" });
        Assert.Equal(HttpStatusCode.NoContent, prevue.StatusCode);
        var statut = favori.GetProperty("evenements").EnumerateArray().Single(e => e.GetProperty("automatique").GetBoolean());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.DeleteAsync($"/api/radar/favoris/{id}/demarches/{statut.GetProperty("id").GetGuid()}")).StatusCode);
        var retrait = await client.DeleteAsync($"/api/radar/favoris/{id}/demarches/{entretien.GetProperty("id").GetGuid()}");
        Assert.Equal(HttpStatusCode.NoContent, retrait.StatusCode);

        var relu = (await client.GetFromJsonAsync<JsonElement>("/api/radar/favoris")).EnumerateArray().Single();
        // Les dates relues de la base sont en UTC (« Z ») : le navigateur ne les prend pas pour l'heure locale.
        Assert.All(relu.GetProperty("evenements").EnumerateArray(), e => Assert.EndsWith("Z", e.GetProperty("survenuLeUtc").GetString()));
        Assert.EndsWith("Z", relu.GetProperty("createdAtUtc").GetString());
        Assert.Equal("Envoyer un remerciement", relu.GetProperty("prochaineAction").GetString());
        Assert.Equal("2026-12-08", relu.GetProperty("prochaineActionLe").GetString());
        Assert.DoesNotContain(relu.GetProperty("evenements").EnumerateArray(), e => e.GetProperty("etape").GetString() == "Entretien");
    }

    [Fact]
    public async Task Import_des_relations_linkedin_puis_correspondances()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var formulaire = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(Export)), "fichier", "Connections.csv" } };
        var import = await client.PutAsync("/api/radar/contacts", formulaire);
        Assert.Equal(HttpStatusCode.OK, import.StatusCode);
        Assert.Equal(1, (await import.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("nombreImportes").GetInt32());

        Assert.Equal(1, (await client.GetFromJsonAsync<JsonElement>("/api/radar/contacts")).GetProperty("nombre").GetInt32());
        var correspondances = await (await client.PostAsJsonAsync("/api/radar/contacts/correspondances", new { noms = new[] { "CGI", "Mirego" } }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var cgi = correspondances.EnumerateArray().Single();
        Assert.Equal("Julie Roy", cgi.GetProperty("contacts")[0].GetProperty("nomComplet").GetString());

        var mauvais = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes("a,b\n1,2")), "fichier", "autre.csv" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync("/api/radar/contacts", mauvais)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/radar/contacts")).StatusCode);
        Assert.Equal(0, (await client.GetFromJsonAsync<JsonElement>("/api/radar/contacts")).GetProperty("nombre").GetInt32());
    }

    [Fact]
    public async Task Courriel_spontane_avec_l_ia_factice()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var id = await AjouterFavoriAsync(client, "Mirego");

        // Sans profil : refus explicite.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/radar/favoris/{id}/courriel", null)).StatusCode);

        await client.PutAsJsonAsync("/api/profil", new
        {
            nomComplet = "Rabi Marhoum",
            titre = "Développeur full stack .NET",
            resumeCv = "Développeur .NET et Angular.",
            anneesExperience = 5,
            competences = new[] { new { nom = "C#", anneesExperience = 5 } },
        });
        var reponse = await client.PostAsync($"/api/radar/favoris/{id}/courriel", null);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var courriel = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Candidature spontanée – Développeur full stack .NET", courriel.GetProperty("objet").GetString());
        Assert.Contains("Mirego", courriel.GetProperty("corps").GetString());
    }

    [Fact]
    public async Task Contrats_publics_desactives_pendant_les_tests()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var signal = await (await client.PostAsJsonAsync("/api/radar/contrats", new { noms = new[] { "CGI" } })).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(0, signal.GetProperty("entreprises").GetArrayLength());
        Assert.Contains("désactivé", signal.GetProperty("erreur").GetString());
        Assert.True(signal.GetProperty("desactive").GetBoolean());
    }
}
