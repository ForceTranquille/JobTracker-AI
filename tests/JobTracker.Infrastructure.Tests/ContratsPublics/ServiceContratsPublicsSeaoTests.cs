using System.IO.Compression;
using System.Net;
using System.Text;
using JobTracker.Infrastructure.ContratsPublics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Tests.ContratsPublics;

/// <summary>Lecture des données ouvertes du SEAO, sans appel réseau (gestionnaire HTTP simulé).</summary>
public sealed class ServiceContratsPublicsSeaoTests
{
    private const string UrlPaquet = "https://donnees.test/paquet";

    private const string Paquet = """
        {
          "success": true,
          "result": {
            "resources": [
              { "name": "Spécifications", "format": "PDF", "url": "https://donnees.test/spec.pdf", "created": "2026-11-30T00:00:00" },
              { "name": "Hebdo 2026-11-16", "format": "JSON", "url": "https://donnees.test/hebdo-16.zip", "created": "2026-11-17T00:00:00" },
              { "name": "Hebdo 2026-11-23", "format": "JSON", "url": "https://donnees.test/hebdo-23.json", "created": "2026-11-24T00:00:00", "last_modified": null },
              { "name": "Non sécurisé", "format": "JSON", "url": "http://donnees.test/ancien.json", "created": "2026-11-29T00:00:00" }
            ]
          }
        }
        """;

    private const string Releases = """
        {
          "releases": [
            {
              "buyer": { "name": "Hydro-Québec" },
              "tender": { "title": "Maintenance applicative" },
              "awards": [
                { "date": "2026-11-20T00:00:00Z", "value": { "amount": 450000.5, "currency": "CAD" }, "suppliers": [ { "name": "CGI inc." }, { "name": "Partenaire" } ] }
              ]
            },
            { "buyer": { "name": "SAAQ" }, "awards": [ { "value": { "amount": "1200" }, "suppliers": [ { "name": "Mirego" } ] } ] },
            { "tender": { "title": "Sans octroi" } }
          ]
        }
        """;

    private static ServiceContratsPublicsSeao Service(GestionnaireSimule gestionnaire, bool active = true) =>
        new(
            new HttpClient(gestionnaire),
            Options.Create(new OptionsSeao { Active = active, UrlPaquet = UrlPaquet }),
            new MemoireContratsPublics(),
            TimeProvider.System,
            NullLogger<ServiceContratsPublicsSeao>.Instance);

    [Fact]
    public async Task Lit_la_ressource_json_la_plus_recente_et_ses_octrois()
    {
        var gestionnaire = new GestionnaireSimule(new()
        {
            [UrlPaquet] = Encoding.UTF8.GetBytes(Paquet),
            ["https://donnees.test/hebdo-23.json"] = Encoding.UTF8.GetBytes(Releases),
        });

        var recents = await Service(gestionnaire).ObtenirAsync();

        Assert.Null(recents.Erreur);
        Assert.Contains("Hebdo 2026-11-23", recents.Source);
        Assert.Equal(["CGI inc.", "Partenaire", "Mirego"], recents.Contrats.Select(c => c.Fournisseur));
        var cgi = recents.Contrats[0];
        Assert.Equal("Hydro-Québec", cgi.Acheteur);
        Assert.Equal("Maintenance applicative", cgi.Titre);
        Assert.Equal(450000.5m, cgi.Montant);
        Assert.Equal(new DateOnly(2026, 11, 20), cgi.Date);
        Assert.Equal(1200m, recents.Contrats[2].Montant);
    }

    [Fact]
    public async Task Lit_le_json_contenu_dans_une_archive_zip()
    {
        using var zip = new MemoryStream();
        using (var archive = new ZipArchive(zip, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var ecriture = new StreamWriter(archive.CreateEntry("seao.json").Open(), Encoding.UTF8);
            ecriture.Write(Releases);
        }

        var paquet = Paquet.Replace("hebdo-23.json", "ancien.json", StringComparison.Ordinal).Replace("hebdo-16.zip\", \"created\": \"2026-11-17", "hebdo-16.zip\", \"created\": \"2026-11-28", StringComparison.Ordinal);
        var gestionnaire = new GestionnaireSimule(new()
        {
            [UrlPaquet] = Encoding.UTF8.GetBytes(paquet),
            ["https://donnees.test/hebdo-16.zip"] = zip.ToArray(),
        });

        var recents = await Service(gestionnaire).ObtenirAsync();

        Assert.Null(recents.Erreur);
        Assert.Equal(3, recents.Contrats.Count);
    }

    [Fact]
    public async Task Une_source_injoignable_donne_un_message_sans_exception_et_reste_en_memoire()
    {
        var gestionnaire = new GestionnaireSimule(new());
        var service = Service(gestionnaire);

        var premiere = await service.ObtenirAsync();
        var seconde = await service.ObtenirAsync();

        Assert.Empty(premiere.Contrats);
        Assert.Contains("Données Québec a répondu 404", premiere.Erreur);
        Assert.Same(premiere, seconde);
        Assert.Equal(1, gestionnaire.NombreAppels);
    }

    [Fact]
    public async Task Desactive_ne_fait_aucun_appel()
    {
        var gestionnaire = new GestionnaireSimule(new());

        var recents = await Service(gestionnaire, active: false).ObtenirAsync();

        Assert.Contains("désactivé", recents.Erreur);
        Assert.Equal(0, gestionnaire.NombreAppels);
    }

    [Fact]
    public void Lit_aussi_un_tableau_de_releases_ou_des_records()
    {
        var tableau = """[ { "awards": [ { "suppliers": [ { "name": "A" } ] } ] } ]""";
        var records = """{ "records": [ { "compiledRelease": { "awards": [ { "suppliers": [ { "name": "B" } ] } ] } } ] }""";

        Assert.Equal("A", ServiceContratsPublicsSeao.LireContrats(new MemoryStream(Encoding.UTF8.GetBytes(tableau))).Single().Fournisseur);
        Assert.Equal("B", ServiceContratsPublicsSeao.LireContrats(new MemoryStream(Encoding.UTF8.GetBytes(records))).Single().Fournisseur);
    }

    private sealed class GestionnaireSimule(Dictionary<string, byte[]> reponses) : HttpMessageHandler
    {
        public int NombreAppels { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            NombreAppels++;
            var url = request.RequestUri!.ToString();
            return Task.FromResult(reponses.TryGetValue(url, out var corps)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(corps) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
