using JobTracker.Application.Abstractions.Offres;
using JobTracker.Infrastructure.Offres;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Tests.Offres;

public class JoobleFournisseurOffresTests
{
    [Fact]
    public void Convertir_lit_les_offres_et_ignore_les_invalides()
    {
        const string json = """
            {
              "totalCount": 3,
              "jobs": [
                {
                  "id": 123456789,
                  "title": "<b>Développeur</b> .NET",
                  "location": "Casablanca",
                  "snippet": "C# &amp; Angular, télétravail partiel",
                  "salary": "15000 - 20000 MAD",
                  "source": "exemple.ma",
                  "type": "CDI",
                  "link": "https://ma.jooble.org/desc/123456789",
                  "company": "Exemple SA",
                  "updated": "2026-11-28T09:15:00.0000000"
                },
                { "id": 2, "title": "", "link": "https://ma.jooble.org/desc/2" },
                { "id": 3, "title": "Sans lien", "link": "javascript:alert(1)" }
              ]
            }
            """;

        var offre = Assert.Single(JoobleFournisseurOffres.Convertir(json));

        Assert.Equal("123456789", offre.IdExterne);
        Assert.Equal("Développeur .NET", offre.Titre);
        Assert.Equal("Exemple SA", offre.NomEntreprise);
        Assert.Equal("Casablanca", offre.Lieu);
        Assert.Equal("C# & Angular, télétravail partiel", offre.Extrait);
        Assert.Equal(new DateOnly(2026, 11, 28), offre.DatePublication);
        Assert.Null(offre.SalaireMin);
    }

    [Fact]
    public void Convertir_refuse_une_reponse_sans_offres()
    {
        Assert.Throws<FournisseurOffresIndisponibleException>(() => JoobleFournisseurOffres.Convertir("{}"));
        Assert.Throws<FournisseurOffresIndisponibleException>(() => JoobleFournisseurOffres.Convertir("pas du json"));
    }

    [Fact]
    public void ConstruireCorps_utilise_le_pays_sans_ville_et_la_recherche_par_employeur()
    {
        var corps = JoobleFournisseurOffres.ConstruireCorps(
            new CritereRecherche("Desjardins", "", 2, 80, "ae", RechercheEntreprise: true));

        Assert.Equal("Desjardins", corps["keywords"]);
        Assert.Equal("United Arab Emirates", corps["location"]);
        Assert.Equal(50, corps["ResultOnPage"]);
        Assert.True((bool)corps["companysearch"]);
    }

    [Theory]
    [InlineData("ma", "https://ma.jooble.org/api/")]
    [InlineData(" AE ", "https://ae.jooble.org/api/")]
    [InlineData("us", "https://jooble.org/api/")]
    [InlineData("gb", "https://uk.jooble.org/api/")]
    public void Chaque_pays_appelle_l_api_de_son_site_jooble(string pays, string attendu) =>
        Assert.Equal(new Uri(attendu), new OptionsJooble().UrlDuPays(pays));

    [Theory]
    [InlineData("lu")]
    [InlineData("om")]
    [InlineData("x.y")]
    public void Un_pays_sans_site_jooble_n_est_pas_pris_en_charge(string pays)
    {
        var options = new OptionsJooble();
        options.Cles[pays] = "cle";

        Assert.Null(options.UrlDuPays(pays));
        Assert.False(new JoobleFournisseurOffres(new HttpClient(), Options.Create(options), TimeProvider.System, NullLogger<JoobleFournisseurOffres>.Instance).PrendEnCharge(pays));
    }

    [Theory]
    [InlineData("https://jooble.org/api")]
    [InlineData(" https://jooble.org/api/ ")]
    public void L_url_par_defaut_mal_ecrite_garde_les_sites_par_pays(string url) =>
        Assert.Equal(new Uri("https://ma.jooble.org/api/"), new OptionsJooble { UrlBase = url }.UrlDuPays("ma"));

    [Fact]
    public async Task La_recherche_est_envoyee_au_site_du_pays()
    {
        var gestionnaire = new GestionnaireEnregistreur();
        var options = new OptionsJooble();
        options.Cles["ma"] = "cle-maroc";
        var jooble = new JoobleFournisseurOffres(new HttpClient(gestionnaire), Options.Create(options), TimeProvider.System, NullLogger<JoobleFournisseurOffres>.Instance);

        await jooble.RechercherAsync(new CritereRecherche("développeur", "Casablanca", 30, 10, "ma"));

        Assert.Equal(new Uri("https://ma.jooble.org/api/cle-maroc"), gestionnaire.Adresse);
    }

    [Fact]
    public async Task Ecarte_les_offres_d_un_autre_site_jooble()
    {
        const string Melange = """
            { "jobs": [
              { "id": 1, "title": "Développeur .NET", "company": "OCP", "location": "Casablanca", "link": "https://ma.jooble.org/desc/1" },
              { "id": 2, "title": "Developer", "company": "Riverside", "location": "Kankakee, IL", "link": "https://jooble.org/desc/2" }
            ] }
            """;

        var offres = await Jooble(Melange).RechercherAsync(new CritereRecherche("développeur", "", 30, 10, "ma"));

        Assert.Equal("OCP", Assert.Single(offres).NomEntreprise);
    }

    [Fact]
    public async Task Signale_une_cle_d_un_autre_pays_quand_toutes_les_offres_viennent_d_ailleurs()
    {
        const string Americaines = """
            { "jobs": [ { "id": 2, "title": "Developer", "company": "Riverside", "location": "Kankakee, IL", "link": "https://jooble.org/desc/2" } ] }
            """;

        var erreur = await Assert.ThrowsAsync<FournisseurOffresIndisponibleException>(
            () => Jooble(Americaines).RechercherAsync(new CritereRecherche("développeur", "", 30, 10, "ma")));

        Assert.Contains("ma.jooble.org", erreur.Message);
        Assert.DoesNotContain("cle-ma", erreur.Message);
    }

    [Fact]
    public async Task Aux_etats_unis_les_offres_d_un_site_de_pays_sont_ecartees()
    {
        const string Melange = """
            { "jobs": [
              { "id": 1, "title": "Developer", "company": "Riverside", "link": "https://jooble.org/desc/1" },
              { "id": 2, "title": "Développeur", "company": "OCP", "link": "https://ma.jooble.org/desc/2" },
              { "id": 3, "title": "Engineer", "company": "Fabrikam", "link": "https://www.jooble.org/desc/3" }
            ] }
            """;

        var offres = await Jooble(Melange, "us").RechercherAsync(new CritereRecherche("developer", "", 30, 10, "us"));

        Assert.Equal(["Riverside", "Fabrikam"], offres.Select(o => o.NomEntreprise));
    }

    [Fact]
    public async Task Une_reponse_vide_ou_une_url_configuree_ne_declenchent_pas_le_garde_fou()
    {
        Assert.Empty(await Jooble("""{ "jobs": [] }""").RechercherAsync(new CritereRecherche("développeur", "", 30, 10, "ma")));

        const string Americaines = """
            { "jobs": [ { "id": 2, "title": "Developer", "company": "Riverside", "link": "https://jooble.org/desc/2" } ] }
            """;
        var proxy = Jooble(Americaines, urlBase: "https://proxy.test/jooble/");
        Assert.Single(await proxy.RechercherAsync(new CritereRecherche("développeur", "", 30, 10, "ma")));
    }

    private static JoobleFournisseurOffres Jooble(string reponse, string pays = "ma", string? urlBase = null)
    {
        var options = new OptionsJooble();
        options.Cles[pays] = $"cle-{pays}";
        if (urlBase is not null)
        {
            options.UrlBase = urlBase;
        }

        return new JoobleFournisseurOffres(
            new HttpClient(new GestionnaireEnregistreur(reponse)), Options.Create(options), TimeProvider.System, NullLogger<JoobleFournisseurOffres>.Instance);
    }

    private sealed class GestionnaireEnregistreur(string reponse = """{ "totalCount": 0, "jobs": [] }""") : HttpMessageHandler
    {
        public Uri? Adresse { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Adresse = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(reponse) });
        }
    }

    [Fact]
    public void Une_url_configuree_sert_pour_tous_les_pays() =>
        Assert.Equal(new Uri("https://proxy.test/jooble/"), new OptionsJooble { UrlBase = "https://proxy.test/jooble/" }.UrlDuPays("ma"));

    [Fact]
    public void CleDuPays_prefere_la_cle_dediee_puis_la_cle_commune()
    {
        var options = new OptionsJooble { Cle = "commune", PaysCle = ["ae"] };
        options.Cles["ma"] = "maroc";

        Assert.Equal("maroc", options.CleDuPays("MA"));
        Assert.Equal("commune", options.CleDuPays("ae"));
        Assert.Null(options.CleDuPays("fr")); // hors des pays de la clé commune
        Assert.Null(new OptionsJooble { Cle = "sans-pays" }.CleDuPays("ae")); // sans PaysCle, la clé est ignorée
    }

    [Fact]
    public void DecrireErreur_ne_revele_aucune_cle()
    {
        Assert.Equal(
            "L'API Jooble a refusé la requête (HTTP 403) : clé Jooble refusée pour ce pays (une clé ne vaut que pour le site Jooble du pays où elle a été demandée ; vérifiez « Offres:Jooble:Cles »).",
            JoobleFournisseurOffres.DecrireErreur(403));
    }
}
