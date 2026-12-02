using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Domain.Referentiels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Source d'offres s'appuyant sur l'API REST officielle de Jooble (<c>POST {UrlBase}{clé}</c>), deuxième source
/// après Adzuna, utile surtout pour le Maroc et les pays du Golfe qu'Adzuna ne couvre pas.
/// </summary>
/// <remarks>
/// <para>
/// Corps envoyé : <c>keywords</c>, <c>location</c> (la ville, ou le nom anglais du pays sans ville),
/// <c>page</c>, <c>ResultOnPage</c> et <c>companysearch</c> (recherche par employeur). Champs lus dans
/// <c>jobs[]</c> : <c>id</c>, <c>title</c>, <c>location</c>, <c>snippet</c>, <c>link</c>, <c>company</c>,
/// <c>updated</c>. Le salaire de Jooble est un texte libre (« 8000 - 12000 MAD ») : il n'est pas repris, la
/// devise n'étant pas fiable.
/// </para>
/// <para>
/// La clé fait partie de l'URL : l'URL n'est jamais journalisée ni reprise dans un message d'erreur (journaux
/// d'<c>IHttpClientFactory</c> retirés pour ce client). L'API ne filtre pas par ancienneté : les offres plus
/// anciennes que <see cref="CritereRecherche.JoursMax"/> sont écartées ici, d'après <c>updated</c>.
/// </para>
/// </remarks>
public sealed class JoobleFournisseurOffres : IFournisseurOffres
{
    /// <summary>Nom de la source, enregistré avec chaque offre.</summary>
    public const string NomSource = "Jooble";

    private readonly HttpClient _httpClient;
    private readonly OptionsJooble _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<JoobleFournisseurOffres> _logger;

    /// <summary>Initialise la source avec le client HTTP typé et les options Jooble.</summary>
    public JoobleFournisseurOffres(
        HttpClient httpClient,
        IOptions<OptionsJooble> options,
        TimeProvider timeProvider,
        ILogger<JoobleFournisseurOffres> logger)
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
    /// <remarks>Un pays est pris en charge s'il a une clé et un site Jooble (pas de site pour le Luxembourg ni Oman).</remarks>
    public bool PrendEnCharge(string pays) => _options.CleDuPays(pays) is not null && _options.UrlDuPays(pays) is not null;

    /// <inheritdoc />
    public async Task<IReadOnlyList<OffreExterne>> RechercherAsync(
        CritereRecherche critere,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(critere);

        var cle = _options.CleDuPays(critere.Pays)
            ?? throw new FournisseurOffresIndisponibleException(
                $"Aucune clé Jooble pour le pays « {critere.Pays} » : configurez « Offres:Jooble:Cles:{critere.Pays} ».");

        // Chaque clé ne vaut que sur l'API du site de son pays (ma.jooble.org pour le Maroc…).
        var api = _options.UrlDuPays(critere.Pays)
            ?? throw new FournisseurOffresIndisponibleException($"Jooble n'a pas de site pour le pays « {critere.Pays} ».");
        using var requete = new HttpRequestMessage(HttpMethod.Post, new Uri(api, Uri.EscapeDataString(cle)))
        {
            Content = JsonContent.Create(ConstruireCorps(critere)),
        };

        HttpResponseMessage reponse;
        try
        {
            reponse = await _httpClient.SendAsync(requete, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new FournisseurOffresIndisponibleException(
                $"Impossible de joindre le site Jooble du pays « {critere.Pays} » (erreur réseau). Vérifiez la connexion.",
                ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FournisseurOffresIndisponibleException("L'API Jooble n'a pas répondu dans le délai imparti.", ex);
        }

        using (reponse)
        {
            if (!reponse.IsSuccessStatusCode)
            {
                var code = (int)reponse.StatusCode;
                _logger.LogWarning("L'API Jooble a répondu HTTP {Code} pour « {MotsCles} » ({Pays}).",
                    code, critere.MotsCles, critere.Pays);
                throw new FournisseurOffresIndisponibleException(DecrireErreur(code));
            }

            string json;
            try
            {
                json = await reponse.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                throw new FournisseurOffresIndisponibleException("La lecture de la réponse de l'API Jooble a échoué.", ex);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new FournisseurOffresIndisponibleException("L'API Jooble n'a pas répondu dans le délai imparti.", ex);
            }

            var aujourdhui = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var limite = aujourdhui.AddDays(-Math.Max(1, critere.JoursMax));
            var offres = GarderLesOffresDuPays(Convertir(json), critere.Pays, api);
            return offres
                .Where(o => o.DatePublication is null || o.DatePublication >= limite)
                .Take(Math.Max(0, critere.NombreMax))
                .ToList();
        }
    }

    /// <summary>
    /// Garde-fou : chaque offre Jooble pointe vers le site du pays qui l'a publiée (<c>https://ma.jooble.org/desc/…</c>).
    /// Une offre d'un autre site (une clé de jooble.org donne des offres américaines) est écartée ; si toutes le sont,
    /// la source est signalée comme mal configurée plutôt que de montrer des offres d'un autre pays.
    /// </summary>
    /// <exception cref="FournisseurOffresIndisponibleException">Si toutes les offres viennent d'un autre site.</exception>
    internal IReadOnlyList<OffreExterne> GarderLesOffresDuPays(IReadOnlyList<OffreExterne> offres, string pays, Uri api)
    {
        // Avec une URL configurée (serveur de test, proxy), le site attendu n'est pas connu : pas de filtre.
        if (!OptionsJooble.SitesParPays.TryGetValue(pays.Trim(), out var site)
            || !string.Equals(api.Host, site, StringComparison.OrdinalIgnoreCase))
        {
            return offres;
        }

        // Hôte exact : les liens Jooble pointent vers le site du pays (ma.jooble.org/desc/…), et une comparaison par
        // suffixe laisserait passer tous les pays quand le site attendu est jooble.org (États-Unis).
        var gardees = offres
            .Where(o => Uri.TryCreate(o.Url, UriKind.Absolute, out var lien) && SansWww(lien.Host).Equals(site, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (offres.Count > 0 && gardees.Count == 0)
        {
            throw new FournisseurOffresIndisponibleException(
                $"Jooble a renvoyé des offres d'un autre pays que « {pays} » : la clé a sans doute été demandée sur un autre site Jooble que {site}.");
        }

        var ecartees = offres.Count - gardees.Count;
        if (ecartees > 0)
        {
            _logger.LogWarning(
                "Jooble : {Ecartees} {Libelle} d'un autre site que {Site} ({Pays}).",
                ecartees, ecartees > 1 ? "offres écartées" : "offre écartée", site, pays);
        }

        return gardees;
    }

    private static string SansWww(string hote) =>
        hote.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? hote[4..] : hote;

    /// <summary>Corps JSON de la recherche (noms de champs exigés par Jooble).</summary>
    internal static Dictionary<string, object> ConstruireCorps(CritereRecherche critere) => new()
    {
        ["keywords"] = critere.MotsCles,
        ["location"] = string.IsNullOrWhiteSpace(critere.Lieu) ? PaysRecherche.NomAnglais(critere.Pays) : critere.Lieu.Trim(),
        ["page"] = 1,
        ["ResultOnPage"] = Math.Clamp(critere.NombreMax, 1, 50),
        ["companysearch"] = critere.RechercheEntreprise,
    };

    /// <summary>Message (en français, sans clé ni URL) d'une réponse d'erreur de l'API Jooble.</summary>
    internal static string DecrireErreur(int code)
    {
        var precision = code switch
        {
            400 => " : requête refusée (vérifiez les critères de la veille)",
            401 or 403 or 404 => " : clé Jooble refusée pour ce pays (une clé ne vaut que pour le site Jooble du pays où elle a été demandée ; vérifiez « Offres:Jooble:Cles »)",
            429 => " : limite de requêtes atteinte, réessayez plus tard",
            >= 500 => " : erreur du service, réessayez plus tard",
            _ => string.Empty,
        };

        var verbe = code is >= 400 and < 500 ? "a refusé la requête" : "a répondu par une erreur";
        return $"L'API Jooble {verbe} (HTTP {code}){precision}.";
    }

    /// <summary>
    /// Convertit le corps JSON d'une recherche Jooble (<c>{ "totalCount": …, "jobs": [ … ] }</c>) en offres externes.
    /// Un résultat sans identifiant, sans titre ou sans lien http(s) est ignoré.
    /// </summary>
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
            throw new FournisseurOffresIndisponibleException("La réponse de l'API Jooble n'est pas un JSON valide.", ex);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("jobs", out var emplois)
                || emplois.ValueKind != JsonValueKind.Array)
            {
                throw new FournisseurOffresIndisponibleException("La réponse de l'API Jooble ne contient pas de liste d'offres.");
            }

            var offres = new List<OffreExterne>();
            foreach (var emploi in emplois.EnumerateArray())
            {
                if (emploi.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var id = LireIdentifiant(emploi);
                var titre = AdzunaFournisseurOffres.NettoyerHtml(LireTexte(emploi, "title"));
                var url = LireTexte(emploi, "link")?.Trim();
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(titre) || !EstUrlHttp(url))
                {
                    continue;
                }

                offres.Add(new OffreExterne(
                    id,
                    titre,
                    AdzunaFournisseurOffres.NettoyerHtml(LireTexte(emploi, "company")) ?? string.Empty,
                    AdzunaFournisseurOffres.NettoyerHtml(LireTexte(emploi, "location")),
                    url!,
                    AdzunaFournisseurOffres.NettoyerHtml(LireTexte(emploi, "snippet")) ?? string.Empty,
                    LireDate(LireTexte(emploi, "updated"))));
            }

            return offres;
        }
    }

    private static string? LireIdentifiant(JsonElement emploi)
    {
        if (!emploi.TryGetProperty("id", out var id))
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

    private static string? LireTexte(JsonElement element, string propriete) =>
        element.TryGetProperty(propriete, out var valeur) && valeur.ValueKind == JsonValueKind.String
            ? valeur.GetString()
            : null;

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
