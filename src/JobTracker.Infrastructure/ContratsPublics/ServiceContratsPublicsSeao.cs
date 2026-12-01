using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using JobTracker.Application.Abstractions.ContratsPublics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.ContratsPublics;

/// <summary>
/// Contrats publics récents lus dans les données ouvertes du SEAO : la description du jeu de données (API CKAN de
/// Données Québec) donne la ressource JSON la plus récente (format inspiré de l'Open Contracting Data Standard),
/// qui est téléchargée (ZIP ou JSON), lue puis gardée en mémoire quelques heures.
/// </summary>
/// <remarks>
/// Lecture tolérante : les « releases » sont cherchées à la racine (tableau, « releases » ou « records »), et pour
/// chaque octroi (« awards ») on retient les fournisseurs, le montant, la date, l'acheteur et l'objet. Une source
/// injoignable ou inattendue donne une erreur explicite, jamais une exception : le radar fonctionne sans ce signal.
/// </remarks>
public sealed class ServiceContratsPublicsSeao(
    HttpClient client,
    IOptions<OptionsSeao> options,
    MemoireContratsPublics memoire,
    TimeProvider timeProvider,
    ILogger<ServiceContratsPublicsSeao> logger) : IServiceContratsPublics
{
    /// <summary>Nombre maximal de contrats gardés en mémoire.</summary>
    public const int MaxContrats = 200_000;

    /// <summary>Nombre maximal de fichiers essayés, du plus récent au plus ancien.</summary>
    public const int MaxFichiersEssayes = 3;

    /// <summary>Nombre maximal de redirections suivies.</summary>
    public const int MaxRedirections = 3;

    /// <summary>Taille maximale de la description du jeu de données (5 Mo).</summary>
    private const long TailleMaxDescription = 5L * 1024 * 1024;

    /// <inheritdoc />
    /// <remarks>
    /// Le téléchargement est partagé entre les requêtes et ne dépend pas de leur annulation : une requête abandonnée
    /// (onglet fermé) arrête seulement d'attendre, le fichier continue d'être lu pour les suivantes. Seul le délai
    /// maximal propre au téléchargement peut l'interrompre.
    /// </remarks>
    public Task<ContratsPublicsRecents> ObtenirAsync(CancellationToken cancellationToken = default)
    {
        var parametres = options.Value;
        if (!parametres.Active)
        {
            return Task.FromResult(new ContratsPublicsRecents([], null, "Le signal des contrats publics est désactivé.", Desactive: true));
        }

        var enCours = memoire.LireOuDemarrer(timeProvider.GetUtcNow(), () => TelechargerEtGarderAsync(parametres));
        return enCours.WaitAsync(cancellationToken);
    }

    private async Task<ContratsPublicsRecents> TelechargerEtGarderAsync(OptionsSeao parametres)
    {
        ContratsPublicsRecents resultat;
        try
        {
            using var delai = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(10, parametres.DelaiMaxSecondes)), timeProvider);
            resultat = await TelechargerAsync(parametres, delai.Token);
        }
#pragma warning disable CA1031 // Une erreur imprévue est gardée en mémoire 30 minutes au lieu de relancer le téléchargement à chaque requête.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogError(ex, "Erreur imprévue pendant la lecture des contrats publics du SEAO.");
            resultat = Erreur("Les contrats publics du SEAO sont injoignables pour l'instant.");
        }

        // Une erreur reste en mémoire moins longtemps (30 minutes) : la source peut revenir.
        var duree = resultat.Erreur is null ? TimeSpan.FromHours(Math.Max(1, parametres.DureeCacheHeures)) : TimeSpan.FromMinutes(30);
        memoire.Ecrire(resultat, timeProvider.GetUtcNow() + duree);
        return resultat;
    }

    private async Task<ContratsPublicsRecents> TelechargerAsync(OptionsSeao parametres, CancellationToken cancellationToken)
    {
        try
        {
            if (!Uri.TryCreate(parametres.UrlPaquet, UriKind.Absolute, out var adressePaquet) || !parametres.EstAutorisee(adressePaquet))
            {
                return Erreur("L'adresse des données du SEAO n'est pas autorisée.");
            }

            using var paquet = await GetAutoriseAsync(adressePaquet, parametres, cancellationToken);
            if (paquet is null)
            {
                return Erreur("Les données du SEAO ont été redirigées vers un site non autorisé.");
            }

            if (!paquet.IsSuccessStatusCode)
            {
                return Erreur($"Données Québec a répondu {(int)paquet.StatusCode}.");
            }

            using var description = new MemoryStream();
            await using (var fluxPaquet = await paquet.Content.ReadAsStreamAsync(cancellationToken))
            {
                if (!await CopierAvecLimiteAsync(fluxPaquet, description, TailleMaxDescription, cancellationToken))
                {
                    return Erreur("La description des données du SEAO est anormalement longue.");
                }
            }

            description.Position = 0;
            var tailleMax = (long)Math.Max(1, parametres.TailleMaxMo) * 1024 * 1024;
            var ressources = ChoisirRessources(description, tailleMax);
            if (ressources.Count == 0)
            {
                return Erreur($"Aucun fichier JSON récent du SEAO ne respecte la limite de {parametres.TailleMaxMo} Mo (« Radar:Seao:TailleMaxMo »).");
            }

            // Du plus récent au plus ancien : un fichier trop gros (cumul annuel…) laisse la place au suivant.
            foreach (var ressource in ressources.Take(MaxFichiersEssayes))
            {
                var adresseFichier = new Uri(ressource.Url);
                if (!parametres.EstAutorisee(adresseFichier))
                {
                    return Erreur("Le fichier du SEAO est publié sur un site non autorisé.");
                }

                using var reponse = await GetAutoriseAsync(adresseFichier, parametres, cancellationToken);
                if (reponse is null)
                {
                    return Erreur("Le fichier du SEAO a été redirigé vers un site non autorisé.");
                }

                if (!reponse.IsSuccessStatusCode)
                {
                    return Erreur($"Le fichier du SEAO n'a pas pu être téléchargé ({(int)reponse.StatusCode}).");
                }

                if (reponse.Content.Headers.ContentLength > tailleMax)
                {
                    logger.LogInformation("SEAO : « {Nom} » dépasse {Limite} Mo, fichier suivant.", ressource.Nom, parametres.TailleMaxMo);
                    continue;
                }

                await using var flux = await reponse.Content.ReadAsStreamAsync(cancellationToken);
                using var memoireFichier = new MemoryStream();
                if (!await CopierAvecLimiteAsync(flux, memoireFichier, tailleMax, cancellationToken))
                {
                    logger.LogInformation("SEAO : « {Nom} » dépasse {Limite} Mo, fichier suivant.", ressource.Nom, parametres.TailleMaxMo);
                    continue;
                }

                memoireFichier.Position = 0;
                using var json = OuvrirJson(memoireFichier, tailleMax);
                if (json is null)
                {
                    logger.LogInformation("SEAO : « {Nom} » est trop gros une fois décompressé, fichier suivant.", ressource.Nom);
                    continue;
                }

                var contrats = LireContrats(json);
                return new ContratsPublicsRecents(contrats, $"SEAO (Données Québec) : {ressource.Nom}", null);
            }

            return Erreur($"Les fichiers récents du SEAO dépassent tous {parametres.TailleMaxMo} Mo (« Radar:Seao:TailleMaxMo »).");
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or InvalidDataException or IOException or UriFormatException)
        {
            logger.LogWarning(ex, "Les contrats publics du SEAO n'ont pas pu être lus.");
            return Erreur("Les contrats publics du SEAO sont injoignables pour l'instant.");
        }
    }

    /// <summary>
    /// GET en suivant au plus <see cref="MaxRedirections"/> redirections, chacune vérifiée avant d'être appelée.
    /// Retourne null si une redirection mène hors des domaines autorisés (ou s'il y en a trop).
    /// </summary>
    private async Task<HttpResponseMessage?> GetAutoriseAsync(Uri adresse, OptionsSeao parametres, CancellationToken cancellationToken)
    {
        for (var saut = 0; saut <= MaxRedirections; saut++)
        {
            var reponse = await client.GetAsync(adresse, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var code = (int)reponse.StatusCode;
            if (code is < 300 or > 399 || reponse.Headers.Location is not { } cible)
            {
                return reponse;
            }

            reponse.Dispose();
            adresse = cible.IsAbsoluteUri ? cible : new Uri(adresse, cible);
            if (!parametres.EstAutorisee(adresse))
            {
                logger.LogWarning("Redirection du SEAO refusée vers {Hote}.", adresse.Host);
                return null;
            }
        }

        return null;
    }

    private static ContratsPublicsRecents Erreur(string message) => new([], null, message);

    /// <summary>
    /// Ressources JSON de la description CKAN (« result.resources » : format, url, created, last_modified, name,
    /// size), de la plus récente à la plus ancienne, sans celles dont la taille annoncée dépasse <paramref name="tailleMax"/>.
    /// </summary>
    public static IReadOnlyList<(string Url, string Nom)> ChoisirRessources(Stream description, long tailleMax = long.MaxValue)
    {
        using var document = JsonDocument.Parse(description);
        if (!document.RootElement.TryGetProperty("result", out var resultat)
            || !resultat.TryGetProperty("resources", out var ressources)
            || ressources.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var candidates = new List<(string Url, string Nom, DateTime Date)>();
        foreach (var r in ressources.EnumerateArray())
        {
            var format = Texte(r, "format") ?? string.Empty;
            var url = Texte(r, "url");
            if (url is null || !format.Contains("json", StringComparison.OrdinalIgnoreCase)
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                continue;
            }

            // Taille annoncée par Données Québec (« size », en octets) : un fichier trop gros n'est même pas tenté.
            if (TailleAnnoncee(r) > tailleMax)
            {
                continue;
            }

            var date = Date(Texte(r, "last_modified")) ?? Date(Texte(r, "created")) ?? DateTime.MinValue;
            candidates.Add((url, Texte(r, "name") ?? "fichier JSON", date));
        }

        return candidates.OrderByDescending(c => c.Date).Select(c => (c.Url, c.Nom)).ToList();
    }

    /// <summary>Taille annoncée par CKAN (« size » : nombre, ou texte numérique), ou <c>null</c>.</summary>
    private static long? TailleAnnoncee(JsonElement ressource)
    {
        if (!ressource.TryGetProperty("size", out var taille))
        {
            return null;
        }

        if (taille.ValueKind == JsonValueKind.Number && taille.TryGetInt64(out var nombre))
        {
            return nombre;
        }

        return taille.ValueKind == JsonValueKind.String
            && long.TryParse(taille.GetString(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var texte)
                ? texte
                : null;
    }

    /// <summary>Lit les contrats octroyés d'un document OCDS (tableau de releases, « releases » ou « records »).</summary>
    public static IReadOnlyList<ContratPublic> LireContrats(Stream json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 128 });
        var contrats = new List<ContratPublic>();
        foreach (var release in Releases(document.RootElement))
        {
            var acheteur = release.TryGetProperty("buyer", out var buyer) ? Texte(buyer, "name") : null;
            var titre = release.TryGetProperty("tender", out var tender) ? Texte(tender, "title") : null;
            if (!release.TryGetProperty("awards", out var awards) || awards.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var award in awards.EnumerateArray())
            {
                var montant = award.TryGetProperty("value", out var valeur) ? Nombre(valeur, "amount") : null;
                var date = Date(Texte(award, "date")) is { } d ? DateOnly.FromDateTime(d) : (DateOnly?)null;
                var objet = Texte(award, "title") ?? titre;
                if (!award.TryGetProperty("suppliers", out var fournisseurs) || fournisseurs.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var fournisseur in fournisseurs.EnumerateArray())
                {
                    if (Texte(fournisseur, "name") is { } nom)
                    {
                        contrats.Add(new ContratPublic(nom, acheteur, objet, montant, date));
                        if (contrats.Count >= MaxContrats)
                        {
                            return contrats;
                        }
                    }
                }
            }
        }

        return contrats;
    }

    private static IEnumerable<JsonElement> Releases(JsonElement racine)
    {
        if (racine.ValueKind == JsonValueKind.Array)
        {
            return racine.EnumerateArray().ToList();
        }

        if (racine.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        if (racine.TryGetProperty("releases", out var releases) && releases.ValueKind == JsonValueKind.Array)
        {
            return releases.EnumerateArray().ToList();
        }

        if (racine.TryGetProperty("records", out var records) && records.ValueKind == JsonValueKind.Array)
        {
            return records.EnumerateArray()
                .Select(r => r.TryGetProperty("compiledRelease", out var c) ? c : r)
                .ToList();
        }

        return [racine];
    }

    /// <summary>
    /// Ouvre le JSON : directement, ou le plus gros fichier .json d'une archive ZIP ; <c>null</c> si ce fichier
    /// décompressé dépasse quatre fois la taille maximale.
    /// </summary>
    private static Stream? OuvrirJson(MemoryStream contenu, long tailleMax)
    {
        var debut = new byte[2];
        _ = contenu.Read(debut, 0, 2);
        contenu.Position = 0;
        if (debut[0] != (byte)'P' || debut[1] != (byte)'K')
        {
            return contenu;
        }

        using var archive = new ZipArchive(contenu, ZipArchiveMode.Read, leaveOpen: true);
        var entree = archive.Entries
            .Where(e => e.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.Length)
            .FirstOrDefault()
            ?? throw new InvalidDataException("L'archive du SEAO ne contient aucun fichier JSON.");

        var json = new MemoryStream();
        using (var lecture = entree.Open())
        {
            if (!CopierAvecLimiteAsync(lecture, json, tailleMax * 4, CancellationToken.None).GetAwaiter().GetResult())
            {
                json.Dispose();
                return null;
            }
        }

        json.Position = 0;
        return json;
    }

    /// <summary>Copie au plus <paramref name="limite"/> octets ; faux si la source est plus longue.</summary>
    private static async Task<bool> CopierAvecLimiteAsync(Stream source, Stream destination, long limite, CancellationToken cancellationToken)
    {
        var tampon = new byte[81_920];
        long total = 0;
        int lus;
        while ((lus = await source.ReadAsync(tampon, cancellationToken)) > 0)
        {
            total += lus;
            if (total > limite)
            {
                return false;
            }

            await destination.WriteAsync(tampon.AsMemory(0, lus), cancellationToken);
        }

        return true;
    }

    private static string? Texte(JsonElement element, string propriete) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(propriete, out var valeur)
        && valeur.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(valeur.GetString())
            ? valeur.GetString()!.Trim()
            : null;

    private static decimal? Nombre(JsonElement element, string propriete)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propriete, out var valeur))
        {
            return null;
        }

        return valeur.ValueKind switch
        {
            JsonValueKind.Number when valeur.TryGetDecimal(out var d) => d,
            JsonValueKind.String when decimal.TryParse(valeur.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) => d,
            _ => null,
        };
    }

    private static DateTime? Date(string? valeur) =>
        valeur is not null && DateTime.TryParse(valeur, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
            ? d
            : null;
}

/// <summary>
/// Contrats publics gardés en mémoire entre les requêtes (service singleton), avec leur date d'expiration, et le
/// téléchargement en cours s'il y en a un (partagé par toutes les requêtes qui l'attendent).
/// </summary>
public sealed class MemoireContratsPublics
{
    private readonly Lock _verrou = new();
    private ContratsPublicsRecents? _contrats;
    private DateTimeOffset _expireLe;
    private Task<ContratsPublicsRecents>? _enCours;

    /// <summary>
    /// Contrats en mémoire s'ils sont encore valides ; sinon le téléchargement en cours, ou un nouveau téléchargement
    /// démarré avec <paramref name="telecharger"/>.
    /// </summary>
    internal Task<ContratsPublicsRecents> LireOuDemarrer(DateTimeOffset maintenant, Func<Task<ContratsPublicsRecents>> telecharger)
    {
        lock (_verrou)
        {
            if (_contrats is not null && maintenant < _expireLe)
            {
                return Task.FromResult(_contrats);
            }

            if (_enCours is null)
            {
                var tache = Task.Run(telecharger);
                _enCours = tache;
                _ = tache.ContinueWith(
                    t =>
                    {
                        lock (_verrou)
                        {
                            if (ReferenceEquals(_enCours, t))
                            {
                                _enCours = null;
                            }
                        }
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }

            return _enCours;
        }
    }

    internal void Ecrire(ContratsPublicsRecents contrats, DateTimeOffset expireLe)
    {
        lock (_verrou)
        {
            _contrats = contrats;
            _expireLe = expireLe;
        }
    }
}
