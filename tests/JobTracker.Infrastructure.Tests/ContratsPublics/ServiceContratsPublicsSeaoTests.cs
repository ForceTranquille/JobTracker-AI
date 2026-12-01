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
            Options.Create(new OptionsSeao { Active = active, UrlPaquet = UrlPaquet, HotesAutorises = ["donnees.test"] }),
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
        Assert.True(recents.Desactive);
        Assert.Equal(0, gestionnaire.NombreAppels);
    }

    [Fact]
    public async Task Refuse_un_fichier_publie_sur_un_autre_site()
    {
        var paquet = Paquet.Replace("https://donnees.test/hebdo-23.json", "https://ailleurs.example/hebdo-23.json", StringComparison.Ordinal)
            .Replace("\"created\": \"2026-11-24", "\"created\": \"2026-11-30", StringComparison.Ordinal);
        var gestionnaire = new GestionnaireSimule(new()
        {
            [UrlPaquet] = Encoding.UTF8.GetBytes(paquet),
            ["https://ailleurs.example/hebdo-23.json"] = Encoding.UTF8.GetBytes(Releases),
        });

        var recents = await Service(gestionnaire).ObtenirAsync();

        Assert.Empty(recents.Contrats);
        Assert.Contains("non autorisé", recents.Erreur);
        Assert.Equal(1, gestionnaire.NombreAppels);
    }

    [Fact]
    public async Task Un_fichier_trop_gros_laisse_la_place_au_plus_recent_suivant()
    {
        // Le plus récent annonce 900 Mo (cumul) ; le suivant dépasse la limite sans l'annoncer ; le troisième convient.
        const string paquet = """
            {
              "result": {
                "resources": [
                  { "name": "Cumul 2026", "format": "JSON", "url": "https://donnees.test/cumul.json", "created": "2026-11-30T00:00:00", "size": "943718400" },
                  { "name": "Hebdo 2026-11-23", "format": "JSON", "url": "https://donnees.test/gros.json", "created": "2026-11-24T00:00:00" },
                  { "name": "Hebdo 2026-11-16", "format": "JSON", "url": "https://donnees.test/hebdo-16.json", "created": "2026-11-17T00:00:00" }
                ]
              }
            }
            """;
        // « gros.json » arrive sans longueur annoncée : c'est la lecture qui s'arrête à la limite.
        var gestionnaire = new GestionnaireSimule(new()
        {
            [UrlPaquet] = Encoding.UTF8.GetBytes(paquet),
            ["https://donnees.test/gros.json"] = new byte[(1024 * 1024) + 10],
            ["https://donnees.test/hebdo-16.json"] = Encoding.UTF8.GetBytes(Releases),
        })
        {
            SansLongueur = { "https://donnees.test/gros.json" },
        };
        var service = new ServiceContratsPublicsSeao(
            new HttpClient(gestionnaire),
            Options.Create(new OptionsSeao { Active = true, UrlPaquet = UrlPaquet, HotesAutorises = ["donnees.test"], TailleMaxMo = 1 }),
            new MemoireContratsPublics(),
            TimeProvider.System,
            NullLogger<ServiceContratsPublicsSeao>.Instance);

        var recents = await service.ObtenirAsync();

        Assert.Null(recents.Erreur);
        Assert.Equal(3, recents.Contrats.Count);
        Assert.Contains("Hebdo 2026-11-16", recents.Source);
        Assert.Equal(3, gestionnaire.NombreAppels);
    }

    [Fact]
    public async Task Ne_suit_pas_une_redirection_vers_un_autre_site()
    {
        var gestionnaire = new GestionnaireSimule(new())
        {
            Redirections = { [UrlPaquet] = "https://interne.example/admin" },
        };

        var recents = await Service(gestionnaire).ObtenirAsync();

        Assert.Contains("non autorisé", recents.Erreur);
        Assert.Equal(1, gestionnaire.NombreAppels);
    }

    [Fact]
    public async Task Suit_une_redirection_vers_un_domaine_autorise()
    {
        var gestionnaire = new GestionnaireSimule(new()
        {
            ["https://donnees.test/paquet-v2"] = Encoding.UTF8.GetBytes(Paquet),
            ["https://donnees.test/hebdo-23.json"] = Encoding.UTF8.GetBytes(Releases),
        })
        {
            Redirections = { [UrlPaquet] = "/paquet-v2" },
        };

        var recents = await Service(gestionnaire).ObtenirAsync();

        Assert.Null(recents.Erreur);
        Assert.Equal(3, recents.Contrats.Count);
    }

    [Fact]
    public void Les_domaines_configures_remplacent_ceux_par_defaut()
    {
        var options = new OptionsSeao { HotesAutorises = ["exemple.test"] };

        Assert.True(options.EstAutorisee(new Uri("https://exemple.test/x")));
        Assert.False(options.EstAutorisee(new Uri("https://www.donneesquebec.ca/x")));
    }

    [Theory]
    [InlineData("https://donneesquebec.ca/x", true)]
    [InlineData("https://www.donneesquebec.ca/x", true)]
    [InlineData("https://donneesquebec.ca.example/x", false)]
    [InlineData("https://faux-donneesquebec.ca/x", false)]
    [InlineData("http://www.donneesquebec.ca/x", false)]
    public void Seuls_les_domaines_autorises_en_https_sont_acceptes(string adresse, bool attendu) =>
        Assert.Equal(attendu, new OptionsSeao().EstAutorisee(new Uri(adresse)));

    [Fact]
    public async Task Une_requete_annulee_n_interrompt_pas_le_telechargement_partage()
    {
        var gestionnaire = new GestionnaireSimule(new()
        {
            [UrlPaquet] = Encoding.UTF8.GetBytes(Paquet),
            ["https://donnees.test/hebdo-23.json"] = Encoding.UTF8.GetBytes(Releases),
        })
        { Retenue = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
        var service = Service(gestionnaire);

        using var annulation = new CancellationTokenSource();
        var abandonnee = service.ObtenirAsync(annulation.Token);
        await annulation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abandonnee);

        gestionnaire.Retenue.SetResult();
        var recents = await service.ObtenirAsync();

        Assert.Null(recents.Erreur);
        Assert.Equal(3, recents.Contrats.Count);
        Assert.Equal(2, gestionnaire.NombreAppels);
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
        private int _nombreAppels;

        public int NombreAppels => Volatile.Read(ref _nombreAppels);

        /// <summary>Adresses dont le corps est envoyé sans longueur annoncée (flux non positionnable).</summary>
        public HashSet<string> SansLongueur { get; } = [];

        /// <summary>Adresses qui répondent par une redirection (302) vers la valeur.</summary>
        public Dictionary<string, string> Redirections { get; } = [];

        /// <summary>Si renseignée, chaque réponse attend qu'elle soit terminée.</summary>
        public TaskCompletionSource? Retenue { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _nombreAppels);
            if (Retenue is not null)
            {
                await Retenue.Task.WaitAsync(cancellationToken);
            }

            var url = request.RequestUri!.ToString();
            if (Redirections.TryGetValue(url, out var cible))
            {
                var redirection = new HttpResponseMessage(HttpStatusCode.Found) { RequestMessage = request };
                redirection.Headers.Location = new Uri(cible, UriKind.RelativeOrAbsolute);
                return redirection;
            }

            if (SansLongueur.Contains(url) && reponses.TryGetValue(url, out var flux))
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new FluxSansLongueur(flux)), RequestMessage = request };
            }

            return reponses.TryGetValue(url, out var corps)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(corps), RequestMessage = request }
                : new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request };
        }
    }

    /// <summary>Flux en lecture seule, non positionnable : sa longueur n'est pas connue d'avance.</summary>
    private sealed class FluxSansLongueur(byte[] contenu) : Stream
    {
        private readonly MemoryStream _interne = new(contenu);

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => _interne.Read(buffer, offset, count);

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
