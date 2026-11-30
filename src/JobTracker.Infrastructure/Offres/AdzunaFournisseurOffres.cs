using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using JobTracker.Application.Abstractions.Offres;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Source d'offres s'appuyant sur l'API officielle d'Adzuna (<c>GET jobs/{pays}/search/1</c>), via un
/// <see cref="HttpClient"/> typé.
/// </summary>
/// <remarks>
/// <para>
/// Les clés sont transmises dans la chaîne de requête (<c>app_id</c>, <c>app_key</c>), comme l'exige Adzuna :
/// l'URL complète n'est donc jamais journalisée ni reprise dans un message d'erreur (les journaux par défaut
/// d'<c>IHttpClientFactory</c> sont retirés pour ce client). Toute défaillance (clés absentes, réseau, délai,
/// code HTTP d'erreur, réponse illisible) est signalée par une <see cref="FournisseurOffresIndisponibleException"/>
/// au message en français.
/// </para>
/// <para>
/// Conditions d'utilisation : chaque offre affichée doit citer Adzuna et renvoyer vers <c>redirect_url</c>
/// (le frontend affiche « Source : Adzuna » et le lien de l'offre).
/// </para>
/// </remarks>
public sealed class AdzunaFournisseurOffres : IFournisseurOffres
{
    /// <summary>Nom de la source, enregistré avec chaque offre.</summary>
    public const string NomSource = "Adzuna";

    /// <summary>Pays couverts par l'API Adzuna (codes de son URL <c>jobs/{pays}/search</c>).</summary>
    public static readonly IReadOnlySet<string> PaysCouverts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "at", "au", "be", "br", "ca", "ch", "de", "es", "fr", "gb", "in", "it", "mx", "nl", "nz", "pl", "sg", "us", "za",
    };

    /// <summary>Balises de bloc (paragraphe, saut de ligne, élément de liste…), remplacées par un saut de ligne.</summary>
    private static readonly Regex _balisesBloc = new(
        @"<\s*/?\s*(?:br|p|div|li|ul|ol|h[1-6]|tr|table)\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Autres balises (mise en forme en ligne), retirées sans espace (« <c>&lt;b&gt;C#&lt;/b&gt;</c> » → « C# »).</summary>
    private static readonly Regex _balisesHtml = new(@"<[^>]*>", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex _espaces = new(@"[ \t ]+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex _lignesVides = new(@"\n{3,}", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private readonly HttpClient _httpClient;
    private readonly OptionsAdzuna _options;
    private readonly ILogger<AdzunaFournisseurOffres> _logger;

    /// <summary>
    /// Initialise la source avec le client HTTP typé (adresse de base configurée) et les options Adzuna.
    /// </summary>
    public AdzunaFournisseurOffres(
        HttpClient httpClient,
        IOptions<OptionsAdzuna> options,
        ILogger<AdzunaFournisseurOffres> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Nom => NomSource;

    /// <inheritdoc />
    /// <remarks>Adzuna ne couvre ni le Maroc ni les pays du Golfe : Jooble prend le relais.</remarks>
    public bool PrendEnCharge(string pays) => PaysCouverts.Contains(pays.Trim());

    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreExterne>> RechercherAsync(
        CritereRecherche critere,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(critere);

        if (!_options.EstConfiguree())
        {
            throw new FournisseurOffresIndisponibleException(
                "Clés Adzuna absentes : configurez Offres:Adzuna:AppId et Offres:Adzuna:AppKey (par exemple avec "
                + "« dotnet user-secrets set \"Offres:Adzuna:AppId\" \"...\" --project src/JobTracker.Api »).");
        }

        using var requete = new HttpRequestMessage(HttpMethod.Get, ConstruireChemin(critere, _options));
        HttpResponseMessage reponse;
        try
        {
            reponse = await _httpClient.SendAsync(requete, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new FournisseurOffresIndisponibleException(
                "Impossible de joindre l'API Adzuna (erreur réseau). Vérifiez la connexion et « Offres:Adzuna:UrlBase ».",
                ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FournisseurOffresIndisponibleException("L'API Adzuna n'a pas répondu dans le délai imparti.", ex);
        }

        using (reponse)
        {
            if (!reponse.IsSuccessStatusCode)
            {
                var code = (int)reponse.StatusCode;
                _logger.LogWarning("L'API Adzuna a répondu HTTP {Code} pour « {MotsCles} » à {Lieu}.",
                    code, critere.MotsCles, critere.Lieu);
                throw new FournisseurOffresIndisponibleException(DecrireErreur(code));
            }

            string json;
            try
            {
                var octets = await reponse.Content.ReadAsByteArrayAsync(cancellationToken);
                json = Encoding.UTF8.GetString(octets);
            }
            catch (HttpRequestException ex)
            {
                throw new FournisseurOffresIndisponibleException("La lecture de la réponse de l'API Adzuna a échoué.", ex);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new FournisseurOffresIndisponibleException("L'API Adzuna n'a pas répondu dans le délai imparti.", ex);
            }

            return Convertir(json);
        }
    }

    /// <summary>
    /// Chemin relatif de la recherche, valeurs encodées :
    /// <c>jobs/{pays}/search/1?app_id=…&amp;app_key=…&amp;what=…&amp;where=…&amp;max_days_old=…&amp;results_per_page=…</c>.
    /// </summary>
    internal static string ConstruireChemin(CritereRecherche critere, OptionsAdzuna options)
    {
        // Pays de la veille s'il est couvert, sinon celui de la configuration (« ca » par défaut).
        var pays = !string.IsNullOrWhiteSpace(critere.Pays) && PaysCouverts.Contains(critere.Pays.Trim())
            ? critere.Pays.Trim().ToLowerInvariant()
            : string.IsNullOrWhiteSpace(options.Pays) ? "ca" : options.Pays.Trim().ToLowerInvariant();
        var chemin = new StringBuilder("jobs/")
            .Append(Uri.EscapeDataString(pays))
            .Append("/search/1")
            .Append("?app_id=").Append(Uri.EscapeDataString(options.AppId?.Trim() ?? string.Empty))
            .Append("&app_key=").Append(Uri.EscapeDataString(options.AppKey?.Trim() ?? string.Empty));

        // Recherche par employeur : filtre « company » d'Adzuna, sans mots-clés.
        chemin.Append(critere.RechercheEntreprise ? "&company=" : "&what=").Append(Uri.EscapeDataString(critere.MotsCles));
        if (!string.IsNullOrWhiteSpace(critere.Lieu))
        {
            chemin.Append("&where=").Append(Uri.EscapeDataString(critere.Lieu));
        }

        chemin
            .Append("&max_days_old=").Append(critere.JoursMax.ToString(CultureInfo.InvariantCulture))
            .Append("&results_per_page=").Append(critere.NombreMax.ToString(CultureInfo.InvariantCulture))
            .Append("&sort_by=date")
            .Append("&content-type=application/json");
        return chemin.ToString();
    }

    /// <summary>
    /// Message (en français, sans secret ni URL) d'une réponse d'erreur de l'API Adzuna.
    /// </summary>
    internal static string DecrireErreur(int code)
    {
        var precision = code switch
        {
            400 => " : requête refusée (vérifiez « Offres:Adzuna:Pays » et les critères de recherche)",
            401 or 403 => " : clés Adzuna invalides (vérifiez Offres:Adzuna:AppId et Offres:Adzuna:AppKey)",
            404 => " : adresse introuvable (vérifiez « Offres:Adzuna:UrlBase » et « Offres:Adzuna:Pays »)",
            429 => " : limite de requêtes atteinte, réessayez plus tard",
            >= 500 => " : erreur du service, réessayez plus tard",
            _ => string.Empty,
        };

        var verbe = code is >= 400 and < 500 ? "a refusé la requête" : "a répondu par une erreur";
        return $"L'API Adzuna {verbe} (HTTP {code}){precision}.";
    }

    /// <summary>
    /// Convertit le corps JSON d'une recherche Adzuna (<c>{ "results": [ … ] }</c>) en offres externes.
    /// </summary>
    /// <remarks>
    /// Champs lus : <c>id</c> (texte ou nombre), <c>title</c>, <c>company.display_name</c>,
    /// <c>location.display_name</c>, <c>redirect_url</c>, <c>description</c>, <c>created</c> (ISO 8601),
    /// <c>salary_min</c>, <c>salary_max</c>. Les balises HTML du titre et de la description sont retirées.
    /// Un résultat sans identifiant, sans titre ou sans URL http(s) est ignoré.
    /// </remarks>
    /// <exception cref="FournisseurOffresIndisponibleException">Si le corps n'est pas un JSON exploitable.</exception>
    internal static IReadOnlyList<OffreExterne> Convertir(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new FournisseurOffresIndisponibleException("La réponse de l'API Adzuna n'est pas un JSON valide.", ex);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("results", out var resultats)
                || resultats.ValueKind != JsonValueKind.Array)
            {
                throw new FournisseurOffresIndisponibleException(
                    "La réponse de l'API Adzuna ne contient pas de liste de résultats.");
            }

            var offres = new List<OffreExterne>();
            foreach (var resultat in resultats.EnumerateArray())
            {
                if (resultat.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var id = LireIdentifiant(resultat);
                var titre = NettoyerHtml(LireTexte(resultat, "title"));
                var url = LireTexte(resultat, "redirect_url")?.Trim();
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(titre) || !EstUrlHttp(url))
                {
                    continue;
                }

                offres.Add(new OffreExterne(
                    id,
                    titre,
                    NettoyerHtml(LireTexte(resultat, "company", "display_name")) ?? string.Empty,
                    NettoyerHtml(LireTexte(resultat, "location", "display_name")),
                    url!,
                    NettoyerHtml(LireTexte(resultat, "description")) ?? string.Empty,
                    LireDate(LireTexte(resultat, "created")),
                    LireMontant(resultat, "salary_min"),
                    LireMontant(resultat, "salary_max")));
            }

            return offres;
        }
    }

    /// <summary>
    /// Retire les balises HTML, décode les entités (« &amp;amp; ») et regroupe les espaces ;
    /// <c>null</c> si le résultat est vide.
    /// </summary>
    internal static string? NettoyerHtml(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        var sansBalises = _balisesHtml.Replace(_balisesBloc.Replace(texte, "\n"), string.Empty);
        var decode = WebUtility.HtmlDecode(sansBalises).Replace("\r\n", "\n").Replace('\r', '\n');
        var lignes = decode.Split('\n').Select(l => _espaces.Replace(l, " ").Trim());
        var resultat = _lignesVides.Replace(string.Join('\n', lignes), "\n\n").Trim();

        return resultat.Length == 0 ? null : resultat;
    }

    private static string? LireIdentifiant(JsonElement resultat)
    {
        if (!resultat.TryGetProperty("id", out var id))
        {
            return null;
        }

        return id.ValueKind switch
        {
            JsonValueKind.String => id.GetString()?.Trim(),
            JsonValueKind.Number => id.GetRawText(),
            _ => null,
        };
    }

    private static string? LireTexte(JsonElement element, params string[] chemin)
    {
        var courant = element;
        foreach (var propriete in chemin)
        {
            if (courant.ValueKind != JsonValueKind.Object || !courant.TryGetProperty(propriete, out var suivant))
            {
                return null;
            }

            courant = suivant;
        }

        return courant.ValueKind == JsonValueKind.String ? courant.GetString() : null;
    }

    private static decimal? LireMontant(JsonElement resultat, string propriete)
    {
        if (!resultat.TryGetProperty(propriete, out var valeur))
        {
            return null;
        }

        if (valeur.ValueKind == JsonValueKind.Number && valeur.TryGetDecimal(out var montant) && montant >= 0)
        {
            return Math.Round(montant, 2);
        }

        return null;
    }

    private static DateOnly? LireDate(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        return DateTimeOffset.TryParse(
            texte,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var date)
            ? DateOnly.FromDateTime(date.UtcDateTime)
            : null;
    }

    private static bool EstUrlHttp(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
