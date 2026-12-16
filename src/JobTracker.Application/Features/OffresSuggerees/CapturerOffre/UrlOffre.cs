using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace JobTracker.Application.Features.OffresSuggerees.CapturerOffre;

/// <summary>
/// Forme canonique de l'adresse d'une offre capturée, pour qu'une même annonce ouverte par des liens différents
/// (paramètres de suivi, page de résultats LinkedIn, aperçu Indeed) ne soit enregistrée qu'une fois.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>LinkedIn : <c>/jobs/view/{id}</c> ou <c>?currentJobId={id}</c> → <c>https://www.linkedin.com/jobs/view/{id}</c>.</item>
/// <item>Indeed : <c>?jk=…</c> ou <c>?vjk=…</c> → <c>https://{hôte}/viewjob?jk=…</c>.</item>
/// <item>Ailleurs : hôte en minuscules, fragment retiré, barre oblique finale retirée, paramètres de suivi
/// (<c>utm_*</c>, <c>trk</c>, <c>gclid</c>…) retirés et autres paramètres triés.</item>
/// </list>
/// </remarks>
public static partial class UrlOffre
{
    private static readonly HashSet<string> _parametresSuivi = new(StringComparer.OrdinalIgnoreCase)
    {
        "trk", "trackingId", "refId", "lipi", "fbclid", "gclid", "msclkid", "mc_cid", "mc_eid", "gh_src", "from", "src",
    };

    /// <summary>Retourne la forme canonique de l'adresse.</summary>
    /// <exception cref="ArgumentException">Si l'adresse n'est pas une URL absolue en http ou https.</exception>
    public static string Normaliser(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("L'URL doit être une URL absolue en http ou https.", nameof(url));
        }

        var hote = uri.Host.ToLowerInvariant();
        var parametres = LireParametres(uri.Query);

        if (EstHote(hote, "linkedin.com"))
        {
            var correspondance = IdLinkedIn().Match(uri.AbsolutePath);
            var id = correspondance.Success ? correspondance.Groups[1].Value : Valeur(parametres, "currentJobId");
            if (id is { Length: > 0 } && id.All(char.IsAsciiDigit))
            {
                return $"https://www.linkedin.com/jobs/view/{id}";
            }
        }

        if (hote.Contains("indeed.", StringComparison.Ordinal))
        {
            var cle = Valeur(parametres, "jk") ?? Valeur(parametres, "vjk");
            if (cle is not null && CleIndeed().IsMatch(cle))
            {
                return $"https://{hote}/viewjob?jk={cle.ToLowerInvariant()}";
            }
        }

        var requete = string.Join('&', parametres
            .Where(p => !p.Cle.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) && !_parametresSuivi.Contains(p.Cle))
            .OrderBy(p => p.Cle, StringComparer.Ordinal)
            .ThenBy(p => p.Valeur, StringComparer.Ordinal)
            .Select(p => p.Valeur.Length == 0
                ? Uri.EscapeDataString(p.Cle)
                : $"{Uri.EscapeDataString(p.Cle)}={Uri.EscapeDataString(p.Valeur)}"));

        var chemin = uri.AbsolutePath.Length > 1 ? uri.AbsolutePath.TrimEnd('/') : string.Empty;
        var port = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        return $"{uri.Scheme}://{hote}{port}{chemin}{(requete.Length > 0 ? "?" + requete : string.Empty)}";
    }

    /// <summary>Empreinte SHA-256 (hexadécimal, 64 caractères) de l'adresse canonique : identifiant externe de l'offre.</summary>
    public static string Empreinte(string urlNormalisee)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(urlNormalisee);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(urlNormalisee)));
    }

    private static bool EstHote(string hote, string domaine) =>
        hote == domaine || hote.EndsWith("." + domaine, StringComparison.Ordinal);

    private static string? Valeur(IEnumerable<(string Cle, string Valeur)> parametres, string cle) =>
        parametres.FirstOrDefault(p => string.Equals(p.Cle, cle, StringComparison.OrdinalIgnoreCase)).Valeur;

    private static List<(string Cle, string Valeur)> LireParametres(string requete)
    {
        var resultat = new List<(string Cle, string Valeur)>();
        foreach (var morceau in requete.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var egal = morceau.IndexOf('=', StringComparison.Ordinal);
            var cle = Decoder(egal < 0 ? morceau : morceau[..egal]);
            var valeur = egal < 0 ? string.Empty : Decoder(morceau[(egal + 1)..]);
            if (cle.Length > 0)
            {
                resultat.Add((cle, valeur));
            }
        }

        return resultat;
    }

    private static string Decoder(string texte) => Uri.UnescapeDataString(texte.Replace('+', ' '));

    [GeneratedRegex(@"^/jobs/view/(?:[^/]*?-)?(\d{5,})(?:/|$)", RegexOptions.IgnoreCase)]
    private static partial Regex IdLinkedIn();

    [GeneratedRegex("^[0-9a-fA-F]{16}$")]
    private static partial Regex CleIndeed();
}
