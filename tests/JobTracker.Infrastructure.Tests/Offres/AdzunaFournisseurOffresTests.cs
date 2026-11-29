using System.Net;
using System.Text;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Infrastructure.Offres;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Tests.Offres;

/// <summary>
/// Conversion des réponses de l'API Adzuna et messages d'erreur, sans appel réseau (gestionnaire HTTP simulé).
/// </summary>
public sealed class AdzunaFournisseurOffresTests
{
    private const string CleTest = "cle-adzuna-de-test-ne-doit-jamais-apparaitre";

    private const string ReponseRecherche = """
        {
          "count": 2,
          "results": [
            {
              "id": "4567890123",
              "title": "<strong>Développeur</strong> .NET &amp; Angular",
              "company": { "display_name": "Contoso Ltée" },
              "location": { "display_name": "Laval, Québec" },
              "redirect_url": "https://www.adzuna.ca/land/ad/4567890123?se=abc",
              "description": "Nous cherchons un développeur <b>C#</b>…<br/>Atout : Azure",
              "created": "2026-11-28T14:05:00Z",
              "salary_min": 80000,
              "salary_max": 95000.5
            },
            {
              "id": 987,
              "title": "Analyste",
              "redirect_url": "https://www.adzuna.ca/land/ad/987"
            },
            { "id": "sans-url", "title": "Ignorée" },
            { "id": "url-invalide", "title": "Ignorée", "redirect_url": "javascript:alert(1)" }
          ]
        }
        """;

    private static readonly CritereRecherche Critere = new("développeur full stack .NET", "Trois-Rivières", 2, 20);

    private static OptionsAdzuna Options(string? appKey = CleTest) => new() { AppId = "id-test", AppKey = appKey };

    private static AdzunaFournisseurOffres CreerFournisseur(GestionnaireSimule gestionnaire, OptionsAdzuna? options = null) =>
        new(
            new HttpClient(gestionnaire) { BaseAddress = new Uri("https://api.adzuna.com/v1/api/") },
            Microsoft.Extensions.Options.Options.Create(options ?? Options()),
            NullLogger<AdzunaFournisseurOffres>.Instance);

    [Fact]
    public void Convertir_lit_les_champs_et_retire_le_html()
    {
        var offres = AdzunaFournisseurOffres.Convertir(ReponseRecherche);

        Assert.Equal(2, offres.Count);
        var premiere = offres[0];
        Assert.Equal("4567890123", premiere.IdExterne);
        Assert.Equal("Développeur .NET & Angular", premiere.Titre);
        Assert.Equal("Contoso Ltée", premiere.NomEntreprise);
        Assert.Equal("Laval, Québec", premiere.Lieu);
        Assert.Equal("https://www.adzuna.ca/land/ad/4567890123?se=abc", premiere.Url);
        Assert.Equal("Nous cherchons un développeur C#…\nAtout : Azure", premiere.Extrait);
        Assert.Equal(new DateOnly(2026, 11, 28), premiere.DatePublication);
        Assert.Equal(80000m, premiere.SalaireMin);
        Assert.Equal(95000.5m, premiere.SalaireMax);

        var seconde = offres[1];
        Assert.Equal("987", seconde.IdExterne);
        Assert.Equal(string.Empty, seconde.NomEntreprise);
        Assert.Null(seconde.Lieu);
        Assert.Equal(string.Empty, seconde.Extrait);
        Assert.Null(seconde.DatePublication);
        Assert.Null(seconde.SalaireMin);
    }

    [Theory]
    [InlineData("pas du json")]
    [InlineData("""{"message":"format inattendu"}""")]
    [InlineData("[1, 2]")]
    public void Convertir_reponse_inexploitable_leve_FournisseurOffresIndisponibleException(string json)
    {
        Assert.Throws<FournisseurOffresIndisponibleException>(() => AdzunaFournisseurOffres.Convertir(json));
    }

    [Fact]
    public void ConstruireChemin_encode_les_valeurs()
    {
        var chemin = AdzunaFournisseurOffres.ConstruireChemin(Critere, Options());

        Assert.StartsWith("jobs/ca/search/1?", chemin, StringComparison.Ordinal);
        Assert.Contains("app_id=id-test", chemin, StringComparison.Ordinal);
        Assert.Contains($"app_key={CleTest}", chemin, StringComparison.Ordinal);
        Assert.Contains("what=d%C3%A9veloppeur%20full%20stack%20.NET", chemin, StringComparison.Ordinal);
        Assert.Contains("where=Trois-Rivi%C3%A8res", chemin, StringComparison.Ordinal);
        Assert.Contains("max_days_old=2", chemin, StringComparison.Ordinal);
        Assert.Contains("results_per_page=20", chemin, StringComparison.Ordinal);
        Assert.Contains("content-type=application/json", chemin, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RechercherAsync_envoie_la_requete_et_convertit_la_reponse()
    {
        var gestionnaire = new GestionnaireSimule(HttpStatusCode.OK, ReponseRecherche);

        var offres = await CreerFournisseur(gestionnaire).RechercherAsync(Critere);

        Assert.Equal(2, offres.Count);
        Assert.Equal(HttpMethod.Get, gestionnaire.DerniereRequete?.Method);
        Assert.Equal("/v1/api/jobs/ca/search/1", gestionnaire.DerniereRequete?.RequestUri?.AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "HTTP 401")]
    [InlineData(HttpStatusCode.TooManyRequests, "HTTP 429")]
    [InlineData(HttpStatusCode.InternalServerError, "HTTP 500")]
    public async Task RechercherAsync_code_d_erreur_leve_une_exception_sans_la_cle_ni_l_url(
        HttpStatusCode code,
        string attendu)
    {
        var gestionnaire = new GestionnaireSimule(code, $$"""{"error":"{{CleTest}}"}""");

        var exception = await Assert.ThrowsAsync<FournisseurOffresIndisponibleException>(
            () => CreerFournisseur(gestionnaire).RechercherAsync(Critere));

        Assert.Contains(attendu, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(CleTest, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("app_key", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RechercherAsync_erreur_reseau_leve_une_exception_sans_la_cle()
    {
        var gestionnaire = new GestionnaireSimule(new HttpRequestException($"Échec vers ...app_key={CleTest}"));

        var exception = await Assert.ThrowsAsync<FournisseurOffresIndisponibleException>(
            () => CreerFournisseur(gestionnaire).RechercherAsync(Critere));

        Assert.DoesNotContain(CleTest, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RechercherAsync_sans_cle_leve_une_exception_sans_appel()
    {
        var gestionnaire = new GestionnaireSimule(HttpStatusCode.OK, ReponseRecherche);

        await Assert.ThrowsAsync<FournisseurOffresIndisponibleException>(
            () => CreerFournisseur(gestionnaire, Options(appKey: null)).RechercherAsync(Critere));

        Assert.Null(gestionnaire.DerniereRequete);
    }

    [Fact]
    public void NettoyerHtml_decode_les_entites_et_regroupe_les_espaces()
    {
        Assert.Equal("C# & .NET", AdzunaFournisseurOffres.NettoyerHtml("  <p>C#&nbsp;&amp;   .NET</p> "));
        Assert.Null(AdzunaFournisseurOffres.NettoyerHtml("<br/> "));
    }

    /// <summary>Gestionnaire HTTP simulé : réponse fixe (ou exception) et dernière requête mémorisée.</summary>
    private sealed class GestionnaireSimule : HttpMessageHandler
    {
        private readonly HttpStatusCode _code;
        private readonly string _corps = string.Empty;
        private readonly Exception? _exception;

        public GestionnaireSimule(HttpStatusCode code, string corps)
        {
            _code = code;
            _corps = corps;
        }

        public GestionnaireSimule(Exception exception)
        {
            _exception = exception;
        }

        public HttpRequestMessage? DerniereRequete { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            DerniereRequete = request;
            if (_exception is not null)
            {
                throw _exception;
            }

            return Task.FromResult(new HttpResponseMessage(_code)
            {
                Content = new StringContent(_corps, Encoding.UTF8, "application/json"),
            });
        }
    }
}
