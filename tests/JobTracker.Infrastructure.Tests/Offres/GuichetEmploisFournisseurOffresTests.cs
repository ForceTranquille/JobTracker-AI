using System.Net;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Infrastructure.Offres;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Tests.Offres;

public class GuichetEmploisFournisseurOffresTests
{
    // Repris du vrai flux (décembre 2026), raccourci : une offre du Guichet-Emplois, une d'un partenaire, deux invalides.
    private const string Flux = """
        <?xml version="1.0" encoding="UTF-8"?>
        <feed xmlns="http://www.w3.org/2005/Atom">
          <title>développeur - Guichet-Emplois</title>
          <updated>2026-12-16T13:07:20Z</updated>
          <entry>
            <title type="html"><![CDATA[Développeur/développeuse d'application Web]]></title>
            <link rel="alternate" type="text/html" href="https://www.guichetemplois.gc.ca/jobsearch/jobposting/50928221"/>
            <id>https://www.guichetemplois.gc.ca/jobsearch/jobSearchRSSfeed?id=3745010</id>
            <updated>2026-12-14T19:00:00Z</updated>
            <summary type="html"><![CDATA[<strong>Numéro de l’offre :</strong> 3745010<br /><strong>Emplacement :</strong> Saint-Laurent (QC)  <br /><strong>Employeur :</strong> Media Graph Depot Inc.<br /><strong>Salaire :</strong> 50 000,00 $ à 60 000,00 $ par année (à négocier)]]></summary>
          </entry>
          <entry>
            <title type="html"><![CDATA[développeur/développeuse de jeux d'ordinateur]]></title>
            <link rel="alternate" type="text/html" href="https://www.guichetemplois.gc.ca/jobsearch/jobposting/50931234"/>
            <updated>2026-12-15T10:00:00Z</updated>
            <summary type="html"><![CDATA[<strong>Numéro de l’offre :</strong> 634726943945133467<br /><strong>Emplacement :</strong> Montréal (QC) <br /><strong>Employeur :</strong> Studio &amp; Cie<br /><strong>Salaire :</strong> 32,50 $ de l'heure]]></summary>
          </entry>
          <entry>
            <title type="html"><![CDATA[]]></title>
            <link rel="alternate" href="https://www.guichetemplois.gc.ca/jobsearch/jobposting/1"/>
          </entry>
          <entry>
            <title type="html"><![CDATA[Sans lien]]></title>
            <link rel="alternate" href="javascript:alert(1)"/>
          </entry>
        </feed>
        """;

    [Fact]
    public void Convertir_lit_les_offres_et_ignore_les_invalides()
    {
        var offres = GuichetEmploisFournisseurOffres.Convertir(Flux);

        Assert.Equal(2, offres.Count);
        var premiere = offres[0];
        Assert.Equal("50928221", premiere.IdExterne);
        Assert.Equal("Développeur/développeuse d'application Web", premiere.Titre);
        Assert.Equal("Media Graph Depot Inc.", premiere.NomEntreprise);
        Assert.Equal("Saint-Laurent (QC)", premiere.Lieu);
        Assert.Equal("https://www.guichetemplois.gc.ca/jobsearch/jobposting/50928221", premiere.Url);
        Assert.Equal(new DateOnly(2026, 12, 14), premiere.DatePublication);
        Assert.Equal(50_000m, premiere.SalaireMin);
        Assert.Equal(60_000m, premiere.SalaireMax);
        Assert.StartsWith("Salaire : 50 000,00 $", premiere.Extrait);

        var seconde = offres[1];
        Assert.Equal("Studio & Cie", seconde.NomEntreprise);
        Assert.Null(seconde.SalaireMin); // salaire horaire : pas converti à l'année
        Assert.Contains("de l'heure", seconde.Extrait);
    }

    [Fact]
    public void Convertir_refuse_une_reponse_qui_n_est_pas_un_flux_atom()
    {
        Assert.Throws<FournisseurOffresIndisponibleException>(() => GuichetEmploisFournisseurOffres.Convertir("<html><body>Erreur</body></html>"));
        Assert.Throws<FournisseurOffresIndisponibleException>(() => GuichetEmploisFournisseurOffres.Convertir("pas du xml"));
    }

    [Fact]
    public void Convertir_refuse_une_dtd()
    {
        const string AvecDtd = """
            <?xml version="1.0"?>
            <!DOCTYPE feed [ <!ENTITY xxe SYSTEM "file:///etc/passwd"> ]>
            <feed xmlns="http://www.w3.org/2005/Atom"><entry><title>&xxe;</title></entry></feed>
            """;

        Assert.Throws<FournisseurOffresIndisponibleException>(() => GuichetEmploisFournisseurOffres.Convertir(AvecDtd));
    }

    [Theory]
    [InlineData("50 000,00 $ à 60 000,00 $ par année (à négocier)", 50000, 60000)]
    [InlineData("$96,235.00 annually", 96235, 96235)]
    [InlineData("75 000 $ par année", 75000, 75000)]
    public void LireSalaireAnnuel_lit_les_formats_francais_et_anglais(string texte, int min, int max)
    {
        var (salaireMin, salaireMax) = GuichetEmploisFournisseurOffres.LireSalaireAnnuel(texte);

        Assert.Equal<decimal?>(min, salaireMin);
        Assert.Equal<decimal?>(max, salaireMax);
    }

    [Theory]
    [InlineData("24,50 $ par année")] // erreur de saisie réelle du flux
    [InlineData("$45.19 to $106.57 hourly")]
    [InlineData("À négocier")]
    [InlineData(null)]
    public void LireSalaireAnnuel_ignore_l_horaire_et_les_montants_invraisemblables(string? texte)
    {
        var (min, max) = GuichetEmploisFournisseurOffres.LireSalaireAnnuel(texte);

        Assert.Null(min);
        Assert.Null(max);
    }

    [Theory]
    [InlineData("Laval, QC", "fprov=QC")]
    [InlineData("Ontario", "fprov=ON")]
    [InlineData("Montréal", "fprov=QC")]
    public void ConstruireAdresse_ajoute_la_province_du_lieu(string lieu, string attendu)
    {
        var adresse = GuichetEmploisFournisseurOffres.ConstruireAdresse(
            OptionsGuichetEmplois.UrlFluxParDefaut, new CritereRecherche("développeur .NET", lieu, 14, 20));

        Assert.Contains(attendu, adresse.Query);
        Assert.Contains("searchstring=d%C3%A9veloppeur%20.NET", adresse.Query);
        Assert.Contains("sort=D", adresse.Query);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Sainte-Julienne")]
    public void ConstruireAdresse_sans_province_connue_cherche_dans_tout_le_canada(string lieu) =>
        Assert.DoesNotContain("fprov", GuichetEmploisFournisseurOffres.ConstruireAdresse(
            OptionsGuichetEmplois.UrlFluxParDefaut, new CritereRecherche("développeur", lieu, 14, 20)).Query);

    [Theory]
    [InlineData("ca", true)]
    [InlineData(" CA ", true)]
    [InlineData("ma", false)]
    [InlineData("us", false)]
    public void Seul_le_canada_est_pris_en_charge(string pays, bool attendu) =>
        Assert.Equal(attendu, Guichet(Flux).PrendEnCharge(pays));

    [Fact]
    public async Task La_recherche_ecarte_les_offres_trop_anciennes_et_respecte_le_nombre_max()
    {
        var gestionnaire = new Gestionnaire(Flux);
        var guichet = Guichet(gestionnaire, new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));

        var recentes = await guichet.RechercherAsync(new CritereRecherche("développeur", "Montréal", 1, 10));
        Assert.Equal("50931234", Assert.Single(recentes).IdExterne);

        var limitees = await guichet.RechercherAsync(new CritereRecherche("développeur", "Montréal", 14, 1));
        Assert.Single(limitees);
        Assert.Equal(2, gestionnaire.Appels);
    }

    [Fact]
    public async Task La_recherche_par_employeur_ne_fait_aucune_requete()
    {
        var gestionnaire = new Gestionnaire(Flux);

        var offres = await Guichet(gestionnaire).RechercherAsync(new CritereRecherche("Desjardins", "", 14, 10, RechercheEntreprise: true));

        Assert.Empty(offres);
        Assert.Equal(0, gestionnaire.Appels);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "trop de requêtes")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "erreur du service")]
    public async Task Une_erreur_http_devient_une_source_indisponible(HttpStatusCode code, string attendu)
    {
        var erreur = await Assert.ThrowsAsync<FournisseurOffresIndisponibleException>(
            () => Guichet(new Gestionnaire(string.Empty, code)).RechercherAsync(new CritereRecherche("développeur", "", 14, 10)));

        Assert.Contains(attendu, erreur.Message);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 5)] // jamais sous les 5 secondes du robots.txt
    [InlineData(10, 10)]
    public void Le_delai_entre_requetes_respecte_le_robots_txt(int configure, int attendu) =>
        Assert.Equal(TimeSpan.FromSeconds(attendu), new OptionsGuichetEmplois { DelaiEntreRequetesSecondes = configure }.DelaiEntreRequetes());

    private static GuichetEmploisFournisseurOffres Guichet(string flux) => Guichet(new Gestionnaire(flux));

    private static GuichetEmploisFournisseurOffres Guichet(Gestionnaire gestionnaire, DateTimeOffset? maintenant = null) =>
        new(
            new HttpClient(gestionnaire),
            Options.Create(new OptionsGuichetEmplois { DelaiEntreRequetesSecondes = 0 }),
            maintenant is null ? TimeProvider.System : new Horloge(maintenant.Value),
            NullLogger<GuichetEmploisFournisseurOffres>.Instance);

    private sealed class Horloge(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }

    private sealed class Gestionnaire(string reponse, HttpStatusCode code = HttpStatusCode.OK) : HttpMessageHandler
    {
        public int Appels { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Appels++;
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(reponse) });
        }
    }
}
