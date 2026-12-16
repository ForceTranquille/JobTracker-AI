using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Domain.Referentiels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Source d'offres s'appuyant sur le flux Atom officiel du Guichet-Emplois (gouvernement du Canada) : aucune clé,
/// offres de tout le Canada, y compris celles de Québec emploi que le Guichet-Emplois reprend.
/// </summary>
/// <remarks>
/// <para>
/// Paramètres envoyés : <c>searchstring</c> (les mots-clés), <c>fprov</c> (le code de la province, déduit du lieu de
/// la veille), <c>sort=D</c> (les plus récentes d'abord) et <c>rows=100</c>. Le flux ne filtre pas par ville : une
/// veille sur « Laval » reçoit les offres de tout le Québec, que le score de correspondance trie ensuite.
/// </para>
/// <para>
/// Chaque entrée donne le titre, le lien vers l'offre (<c>…/jobposting/50928221</c>), la date de mise à jour et un
/// résumé HTML (« Emplacement : Montréal (QC) », « Employeur : … », « Salaire : … »). Le flux ne permet pas de
/// chercher par employeur : la recherche des entreprises suivies renvoie une liste vide.
/// </para>
/// <para>
/// Les requêtes sont espacées d'au moins 5 secondes, comme le demande le robots.txt du site, quel que soit le
/// nombre de veilles à collecter.
/// </para>
/// </remarks>
public sealed class GuichetEmploisFournisseurOffres : IFournisseurOffres
{
    /// <summary>Nom de la source, enregistré avec chaque offre.</summary>
    public const string NomSource = "Guichet-Emplois";

    /// <summary>Nombre d'entrées demandées au flux (le maximum qu'il accepte).</summary>
    internal const int EntreesParRequete = 100;

    /// <summary>En dessous de ce montant, un salaire dit « annuel » est une erreur de saisie (ex. « 24,50 $ par année »).</summary>
    internal const decimal SalaireAnnuelPlausibleMin = 15_000m;

    // Une seule file pour toute l'application : toutes les requêtes visent le même site.
    private static readonly SemaphoreSlim _file = new(1, 1);
    private static DateTimeOffset _derniereRequete = DateTimeOffset.MinValue;

    private static readonly XNamespace _atom = "http://www.w3.org/2005/Atom";

    // « <strong>Emplacement :</strong> Montréal (QC) <br /> » : libellé, puis valeur jusqu'à la balise suivante.
    private static readonly Regex _champResume = new(
        @"<strong>\s*(?<libelle>[^<]+?)\s*:?\s*</strong>\s*(?<valeur>[^<]*)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    // Montants : « 50 000,00 », « 96,235.00 », « 45.19 ».
    private static readonly Regex _montant = new(
        @"\d[\d\s\u00A0\u202F,.]*\d|\d",
        RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    private readonly HttpClient _httpClient;
    private readonly OptionsGuichetEmplois _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GuichetEmploisFournisseurOffres> _logger;

    /// <summary>Initialise la source avec le client HTTP typé et les options du Guichet-Emplois.</summary>
    public GuichetEmploisFournisseurOffres(
        HttpClient httpClient,
        IOptions<OptionsGuichetEmplois> options,
        TimeProvider timeProvider,
        ILogger<GuichetEmploisFournisseurOffres> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Nom => NomSource;

    /// <inheritdoc />
    /// <remarks>Le Guichet-Emplois ne publie que des offres au Canada.</remarks>
    public bool PrendEnCharge(string pays) =>
        string.Equals((pays ?? string.Empty).Trim(), PaysRecherche.ParDefaut, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreExterne>> RechercherAsync(
        CritereRecherche critere,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(critere);

        // Le flux cherche dans les titres de postes, pas par employeur.
        if (critere.RechercheEntreprise || string.IsNullOrWhiteSpace(critere.MotsCles) || critere.NombreMax <= 0)
        {
            return [];
        }

        var adresse = ConstruireAdresse(_options.UrlFlux, critere);
        var xml = await TelechargerAsync(adresse, critere, cancellationToken);

        var aujourdhui = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var limite = aujourdhui.AddDays(-Math.Max(1, critere.JoursMax));
        return Convertir(xml)
            .Where(o => o.DatePublication is null || o.DatePublication >= limite)
            .Take(critere.NombreMax)
            .ToList();
    }

    /// <summary>Adresse du flux pour ce critère (mots-clés et, si le lieu la désigne, province).</summary>
    internal static Uri ConstruireAdresse(string urlFlux, CritereRecherche critere)
    {
        var parametres = new List<string>
        {
            $"searchstring={Uri.EscapeDataString(critere.MotsCles.Trim())}",
        };

        var province = DeduireProvince(critere.Lieu);
        if (province is not null)
        {
            parametres.Add($"fprov={province.Code}");
        }

        parametres.Add("sort=D");
        parametres.Add($"rows={EntreesParRequete}");

        var separateur = urlFlux.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        return new Uri($"{urlFlux.Trim()}{separateur}{string.Join('&', parametres)}", UriKind.Absolute);
    }

    /// <summary>
    /// Province désignée par le lieu d'une veille : « Laval, QC », « Ontario », ou une ville que le référentiel
    /// rattache à sa province (« Montréal »). Null pour une ville inconnue : la recherche couvre alors tout le Canada.
    /// </summary>
    internal static ProvinceCanada? DeduireProvince(string? lieu)
    {
        if (string.IsNullOrWhiteSpace(lieu))
        {
            return null;
        }

        return ProvincesCanada.Deduire(lieu)
            ?? ProvincesCanada.Toutes.FirstOrDefault(p => p.Lieux.Contains(lieu.Trim(), StringComparer.OrdinalIgnoreCase));
    }

    private async Task<string> TelechargerAsync(Uri adresse, CritereRecherche critere, CancellationToken cancellationToken)
    {
        await _file.WaitAsync(cancellationToken);
        try
        {
            var delai = _options.DelaiEntreRequetes();
            if (delai > TimeSpan.Zero)
            {
                // Jamais plus que le délai lui-même : une horloge reculée ne doit pas bloquer la collecte.
                var attente = _derniereRequete + delai - _timeProvider.GetUtcNow();
                if (attente > TimeSpan.Zero)
                {
                    await Task.Delay(attente < delai ? attente : delai, _timeProvider, cancellationToken);
                }
            }

            try
            {
                using var reponse = await _httpClient.GetAsync(adresse, cancellationToken);
                if (!reponse.IsSuccessStatusCode)
                {
                    var code = (int)reponse.StatusCode;
                    _logger.LogWarning("Le Guichet-Emplois a répondu HTTP {Code} pour « {MotsCles} ».", code, critere.MotsCles);
                    throw new FournisseurOffresIndisponibleException(DecrireErreur(code));
                }

                return await reponse.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                throw new FournisseurOffresIndisponibleException(
                    "Impossible de joindre le Guichet-Emplois (erreur réseau). Vérifiez la connexion.", ex);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new FournisseurOffresIndisponibleException("Le Guichet-Emplois n'a pas répondu dans le délai imparti.", ex);
            }
        }
        finally
        {
            _derniereRequete = _timeProvider.GetUtcNow();
            _file.Release();
        }
    }

    /// <summary>Message (en français) d'une réponse d'erreur du Guichet-Emplois.</summary>
    internal static string DecrireErreur(int code)
    {
        var precision = code switch
        {
            429 => " : trop de requêtes, réessayez plus tard",
            >= 500 => " : erreur du service, réessayez plus tard",
            _ => string.Empty,
        };

        var verbe = code is >= 400 and < 500 ? "a refusé la requête" : "a répondu par une erreur";
        return $"Le Guichet-Emplois {verbe} (HTTP {code}){precision}.";
    }

    /// <summary>
    /// Convertit le flux Atom en offres externes. Une entrée sans titre ou sans lien http(s) est ignorée.
    /// </summary>
    /// <exception cref="FournisseurOffresIndisponibleException">Si le corps n'est pas un flux Atom exploitable.</exception>
    internal static IReadOnlyList<OffreExterne> Convertir(string xml)
    {
        XDocument document;
        try
        {
            // Pas de DTD ni de ressource externe : le flux n'en a pas besoin, et c'est la porte des attaques XXE.
            var reglages = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var lecteur = XmlReader.Create(new StringReader(xml), reglages);
            document = XDocument.Load(lecteur);
        }
        catch (XmlException ex)
        {
            throw new FournisseurOffresIndisponibleException("La réponse du Guichet-Emplois n'est pas un flux Atom valide.", ex);
        }

        var flux = document.Root;
        if (flux is null || flux.Name != _atom + "feed")
        {
            throw new FournisseurOffresIndisponibleException("La réponse du Guichet-Emplois ne contient pas de liste d'offres.");
        }

        var offres = new List<OffreExterne>();
        foreach (var entree in flux.Elements(_atom + "entry"))
        {
            var titre = AdzunaFournisseurOffres.NettoyerHtml(entree.Element(_atom + "title")?.Value);
            var url = LireLien(entree);
            if (string.IsNullOrWhiteSpace(titre) || url is null)
            {
                continue;
            }

            var champs = LireResume(entree.Element(_atom + "summary")?.Value);
            var id = IdentifiantDuLien(url) ?? Champ(champs, "Numéro", "Job number") ?? url.AbsoluteUri;
            var salaire = Champ(champs, "Salaire", "Salary");
            var (salaireMin, salaireMax) = LireSalaireAnnuel(salaire);

            offres.Add(new OffreExterne(
                id,
                titre,
                Champ(champs, "Employeur", "Employer") ?? string.Empty,
                Champ(champs, "Emplacement", "Location"),
                url.AbsoluteUri,
                salaire is null ? string.Empty : $"Salaire : {salaire}",
                LireDate(entree.Element(_atom + "updated")?.Value),
                salaireMin,
                salaireMax));
        }

        return offres;
    }

    private static Uri? LireLien(XElement entree)
    {
        var href = entree.Elements(_atom + "link")
            .FirstOrDefault(l => (string?)l.Attribute("rel") is null or "alternate")
            ?.Attribute("href")?.Value.Trim();

        return Uri.TryCreate(href, UriKind.Absolute, out var lien)
            && (lien.Scheme == Uri.UriSchemeHttp || lien.Scheme == Uri.UriSchemeHttps)
                ? lien
                : null;
    }

    /// <summary>Numéro d'affichage, dernier segment du lien (<c>…/jobposting/50928221</c>).</summary>
    private static string? IdentifiantDuLien(Uri lien)
    {
        var dernier = lien.Segments.LastOrDefault()?.Trim('/');
        return !string.IsNullOrEmpty(dernier) && dernier.All(char.IsAsciiDigit) ? dernier : null;
    }

    /// <summary>Champs du résumé HTML (libellé → valeur), entités décodées et espaces regroupés.</summary>
    internal static Dictionary<string, string> LireResume(string? resume)
    {
        var champs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(resume))
        {
            return champs;
        }

        foreach (Match correspondance in _champResume.Matches(resume))
        {
            var libelle = Regex.Replace(WebUtility.HtmlDecode(correspondance.Groups["libelle"].Value), @"\s+", " ").Trim();
            var valeur = AdzunaFournisseurOffres.NettoyerHtml(correspondance.Groups["valeur"].Value);
            if (libelle.Length > 0 && !string.IsNullOrWhiteSpace(valeur))
            {
                champs.TryAdd(libelle, valeur);
            }
        }

        return champs;
    }

    /// <summary>Valeur du premier champ dont le libellé commence par l'un des préfixes (français ou anglais).</summary>
    private static string? Champ(Dictionary<string, string> champs, params string[] prefixes) =>
        champs.FirstOrDefault(c => prefixes.Any(p => c.Key.StartsWith(p, StringComparison.OrdinalIgnoreCase))).Value;

    /// <summary>
    /// Salaire annuel minimal et maximal, seulement quand l'offre l'exprime à l'année (« par année », « annually »).
    /// Un salaire horaire n'est pas converti : le nombre d'heures par semaine n'est pas connu.
    /// </summary>
    internal static (decimal? Min, decimal? Max) LireSalaireAnnuel(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte)
            || !(texte.Contains("année", StringComparison.OrdinalIgnoreCase)
                || texte.Contains("annuel", StringComparison.OrdinalIgnoreCase)
                || texte.Contains("annually", StringComparison.OrdinalIgnoreCase)
                || texte.Contains("year", StringComparison.OrdinalIgnoreCase)))
        {
            return (null, null);
        }

        var montants = _montant.Matches(texte)
            .Select(m => LireMontant(m.Value))
            .Where(m => m is >= SalaireAnnuelPlausibleMin)
            .Select(m => m!.Value)
            .ToList();

        return montants.Count switch
        {
            0 => (null, null),
            1 => (montants[0], montants[0]),
            _ => (montants.Min(), montants.Max()),
        };
    }

    /// <summary>« 50 000,00 » (français) ou « 96,235.00 » (anglais) → 50000.00 / 96235.00.</summary>
    private static decimal? LireMontant(string brut)
    {
        var chiffres = new string(brut.Where(c => !char.IsWhiteSpace(c) && c != '\u00A0' && c != '\u202F').ToArray());

        // Le dernier séparateur suivi de deux chiffres est la décimale ; les autres séparent les milliers.
        var dernier = chiffres.LastIndexOfAny([',', '.']);
        if (dernier >= 0 && chiffres.Length - dernier - 1 == 2)
        {
            chiffres = chiffres[..dernier].Replace(",", string.Empty).Replace(".", string.Empty) + "." + chiffres[(dernier + 1)..];
        }
        else
        {
            chiffres = chiffres.Replace(",", string.Empty).Replace(".", string.Empty);
        }

        return decimal.TryParse(chiffres, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var montant)
            ? montant
            : null;
    }

    private static DateOnly? LireDate(string? texte) =>
        DateTimeOffset.TryParse(
            texte,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var date)
            ? DateOnly.FromDateTime(date.UtcDateTime)
            : null;
}
