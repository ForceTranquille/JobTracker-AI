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

    /// <inheritdoc />
    public async Task<ContratsPublicsRecents> ObtenirAsync(CancellationToken cancellationToken = default)
    {
        var parametres = options.Value;
        if (!parametres.Active)
        {
            return new ContratsPublicsRecents([], null, "Le signal des contrats publics est désactivé.");
        }

        var maintenant = timeProvider.GetUtcNow();
        if (memoire.Lire(maintenant) is { } enMemoire)
        {
            return enMemoire;
        }

        await memoire.Verrou.WaitAsync(cancellationToken);
        try
        {
            if (memoire.Lire(maintenant) is { } lu)
            {
                return lu;
            }

            var resultat = await TelechargerAsync(parametres, cancellationToken);
            // Une erreur reste en mémoire moins longtemps (30 minutes) : la source peut revenir.
            var duree = resultat.Erreur is null ? TimeSpan.FromHours(Math.Max(1, parametres.DureeCacheHeures)) : TimeSpan.FromMinutes(30);
            memoire.Ecrire(resultat, maintenant + duree);
            return resultat;
        }
        finally
        {
            memoire.Verrou.Release();
        }
    }

    private async Task<ContratsPublicsRecents> TelechargerAsync(OptionsSeao parametres, CancellationToken cancellationToken)
    {
        try
        {
            using var paquet = await client.GetAsync(parametres.UrlPaquet, cancellationToken);
            if (!paquet.IsSuccessStatusCode)
            {
                return Erreur($"Données Québec a répondu {(int)paquet.StatusCode}.");
            }

            var ressource = ChoisirRessource(await paquet.Content.ReadAsStreamAsync(cancellationToken));
            if (ressource is null)
            {
                return Erreur("Aucun fichier JSON récent n'est publié pour le SEAO.");
            }

            using var reponse = await client.GetAsync(ressource.Value.Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!reponse.IsSuccessStatusCode)
            {
                return Erreur($"Le fichier du SEAO n'a pas pu être téléchargé ({(int)reponse.StatusCode}).");
            }

            var tailleMax = (long)Math.Max(1, parametres.TailleMaxMo) * 1024 * 1024;
            if (reponse.Content.Headers.ContentLength > tailleMax)
            {
                return Erreur("Le fichier du SEAO est plus gros que prévu.");
            }

            await using var flux = await reponse.Content.ReadAsStreamAsync(cancellationToken);
            using var memoireFichier = new MemoryStream();
            await CopierAvecLimiteAsync(flux, memoireFichier, tailleMax, cancellationToken);
            memoireFichier.Position = 0;

            var contrats = LireContrats(OuvrirJson(memoireFichier, tailleMax));
            return new ContratsPublicsRecents(contrats, $"SEAO (Données Québec) : {ressource.Value.Nom}", null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidDataException or IOException)
        {
            logger.LogWarning(ex, "Les contrats publics du SEAO n'ont pas pu être lus.");
            return Erreur("Les contrats publics du SEAO sont injoignables pour l'instant.");
        }
    }

    private static ContratsPublicsRecents Erreur(string message) => new([], null, message);

    /// <summary>
    /// Ressource JSON la plus récente de la description CKAN (« result.resources » : format, url, created,
    /// last_modified, name).
    /// </summary>
    public static (string Url, string Nom)? ChoisirRessource(Stream description)
    {
        using var document = JsonDocument.Parse(description);
        if (!document.RootElement.TryGetProperty("result", out var resultat)
            || !resultat.TryGetProperty("resources", out var ressources)
            || ressources.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        (string Url, string Nom, DateTime Date)? meilleure = null;
        foreach (var r in ressources.EnumerateArray())
        {
            var format = Texte(r, "format") ?? string.Empty;
            var url = Texte(r, "url");
            if (url is null || !format.Contains("json", StringComparison.OrdinalIgnoreCase)
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                continue;
            }

            var date = Date(Texte(r, "last_modified")) ?? Date(Texte(r, "created")) ?? DateTime.MinValue;
            if (meilleure is null || date > meilleure.Value.Date)
            {
                meilleure = (url, Texte(r, "name") ?? "fichier JSON", date);
            }
        }

        return meilleure is { } m ? (m.Url, m.Nom) : null;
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

    /// <summary>Ouvre le JSON : directement, ou le plus gros fichier .json d'une archive ZIP.</summary>
    private static Stream OuvrirJson(MemoryStream contenu, long tailleMax)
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
            CopierAvecLimiteAsync(lecture, json, tailleMax * 4, CancellationToken.None).GetAwaiter().GetResult();
        }

        json.Position = 0;
        return json;
    }

    private static async Task CopierAvecLimiteAsync(Stream source, Stream destination, long limite, CancellationToken cancellationToken)
    {
        var tampon = new byte[81_920];
        long total = 0;
        int lus;
        while ((lus = await source.ReadAsync(tampon, cancellationToken)) > 0)
        {
            total += lus;
            if (total > limite)
            {
                throw new InvalidDataException("Le fichier du SEAO dépasse la taille maximale.");
            }

            await destination.WriteAsync(tampon.AsMemory(0, lus), cancellationToken);
        }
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
/// Contrats publics gardés en mémoire entre les requêtes (service singleton), avec leur date d'expiration.
/// </summary>
public sealed class MemoireContratsPublics
{
    private ContratsPublicsRecents? _contrats;
    private DateTimeOffset _expireLe;

    /// <summary>Un seul téléchargement à la fois.</summary>
    internal SemaphoreSlim Verrou { get; } = new(1, 1);

    internal ContratsPublicsRecents? Lire(DateTimeOffset maintenant) => _contrats is not null && maintenant < _expireLe ? _contrats : null;

    internal void Ecrire(ContratsPublicsRecents contrats, DateTimeOffset expireLe)
    {
        _contrats = contrats;
        _expireLe = expireLe;
    }
}
