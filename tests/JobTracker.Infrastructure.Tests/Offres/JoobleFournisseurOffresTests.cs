using JobTracker.Application.Abstractions.Offres;
using JobTracker.Infrastructure.Offres;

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
    [InlineData("x.y", "https://jooble.org/api/")]
    public void Chaque_pays_appelle_l_api_de_son_site_jooble(string pays, string attendu) =>
        Assert.Equal(new Uri(attendu), new OptionsJooble().UrlDuPays(pays));

    [Fact]
    public void Une_url_configuree_sert_pour_tous_les_pays() =>
        Assert.Equal(new Uri("https://proxy.test/jooble/"), new OptionsJooble { UrlBase = "https://proxy.test/jooble/" }.UrlDuPays("ma"));

    [Fact]
    public void CleDuPays_prefere_la_cle_dediee_puis_la_cle_commune()
    {
        var options = new OptionsJooble { Cle = "commune" };
        options.Cles["ma"] = "maroc";

        Assert.Equal("maroc", options.CleDuPays("MA"));
        Assert.Equal("commune", options.CleDuPays("ae"));
        Assert.Null(options.CleDuPays("fr")); // hors des pays de la clé commune
    }

    [Fact]
    public void DecrireErreur_ne_revele_aucune_cle()
    {
        Assert.Equal(
            "L'API Jooble a refusé la requête (HTTP 403) : clé Jooble invalide pour ce pays (vérifiez « Offres:Jooble:Cles »).",
            JoobleFournisseurOffres.DecrireErreur(403));
    }
}
