using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Features.FonctionPublique.ImporterAlerteCourriel;

/// <summary>
/// Lit une alerte courriel d'Emplois en ligne (fichier .eml enregistré depuis Outlook, page HTML ou texte copié) et
/// en extrait les offres : chaque lien vers la plateforme d'emplois du gouvernement est une offre, dont le titre
/// est le texte du lien (ou la ligne qui le précède) et l'organisme la ligne suivante.
/// </summary>
/// <remarks>
/// Le format exact des alertes peut changer : la lecture reste volontairement tolérante, et l'utilisateur peut
/// corriger chaque offre importée. Seuls les liens des domaines officiels sont retenus, ce qui écarte les liens
/// de désabonnement, de suivi ou d'hameçonnage.
/// </remarks>
public static partial class LecteurAlerteCourriel
{
    /// <summary>Taille maximale d'une alerte : 2 Mo.</summary>
    public const int TailleMaxOctets = 2 * 1024 * 1024;

    /// <summary>Nombre maximal d'offres lues dans une alerte.</summary>
    public const int NombreMaxOffres = 50;

    /// <summary>Domaines officiels dont les liens sont des offres.</summary>
    private static readonly string[] _domaines = ["carrieres.gouv.qc.ca"];

    private static readonly Dictionary<string, int> _mois = new(StringComparer.OrdinalIgnoreCase)
    {
        ["janvier"] = 1, ["février"] = 2, ["fevrier"] = 2, ["mars"] = 3, ["avril"] = 4, ["mai"] = 5, ["juin"] = 6,
        ["juillet"] = 7, ["août"] = 8, ["aout"] = 8, ["septembre"] = 9, ["octobre"] = 10, ["novembre"] = 11,
        ["décembre"] = 12, ["decembre"] = 12,
    };

    /// <summary>Lit les offres d'une alerte.</summary>
    /// <param name="contenu">Contenu brut : .eml, HTML ou texte.</param>
    public static IReadOnlyList<OffreLue> Lire(byte[] contenu)
    {
        ArgumentNullException.ThrowIfNull(contenu);
        var brut = Encoding.UTF8.GetString(contenu);
        var corps = EstCourriel(brut) ? CorpsDuCourriel(brut) : brut;
        var lignes = EnLignes(corps);

        var offres = new List<OffreLue>();
        for (var i = 0; i < lignes.Count && offres.Count < NombreMaxOffres; i++)
        {
            foreach (Match lien in Url().Matches(lignes[i].Texte))
            {
                var url = NettoyerUrl(lien.Value);
                if (url is null || offres.Any(o => o.Url == url))
                {
                    continue;
                }

                // Le titre : le texte du lien HTML, sinon le reste de la ligne, sinon la ligne précédente.
                var titre = lignes[i].Ancre
                    ?? Nettoyer(lignes[i].Texte.Replace(lien.Value, string.Empty, StringComparison.Ordinal))
                    ?? Precedente(lignes, i);
                if (titre is null || EstGenerique(titre))
                {
                    continue;
                }

                var voisinage = string.Join('\n', lignes.Skip(Math.Max(0, i - 2)).Take(6).Select(l => l.Texte));
                var (debut, fin) = Dates(voisinage);
                offres.Add(new OffreLue(
                    Tronquer(titre, 200),
                    Tronquer(Suivante(lignes, i) ?? "Gouvernement du Québec", 200),
                    DevinerCorps(titre),
                    url,
                    Numero().Match(url) is { Success: true } n ? n.Groups[1].Value : null,
                    debut,
                    fin));
            }
        }

        return offres;
    }

    /// <summary>Corps d'emploi probable d'après le titre ; « autre » si rien ne correspond.</summary>
    public static string DevinerCorps(string titre)
    {
        var t = SansAccents(titre).ToLowerInvariant();
        if (t.Contains("technici", StringComparison.Ordinal) && (t.Contains("informatique", StringComparison.Ordinal) || t.Contains("programmation", StringComparison.Ordinal)))
        {
            return "technicien-informatique";
        }

        if (t.Contains("technici", StringComparison.Ordinal) && (t.Contains("administration", StringComparison.Ordinal) || t.Contains("documentaire", StringComparison.Ordinal)))
        {
            return "technicien-administration";
        }

        if (t.Contains("secretariat", StringComparison.Ordinal) || t.Contains("agent de bureau", StringComparison.Ordinal) || t.Contains("agente de bureau", StringComparison.Ordinal))
        {
            return "agent-secretariat";
        }

        if (t.Contains("intelligence artificielle", StringComparison.Ordinal))
        {
            return "conseiller-ia";
        }

        if (t.Contains("analyste", StringComparison.Ordinal) || (t.Contains("conseill", StringComparison.Ordinal) && t.Contains("informatique", StringComparison.Ordinal)))
        {
            return "analyste-informatique";
        }

        return CorpsEmploiPublics.CodeAutre;
    }

    /// <summary>Période d'inscription : « du 7 décembre 2026 au 11 janvier 2027 », sinon la seule date trouvée (date limite).</summary>
    internal static (DateOnly? Debut, DateOnly? Fin) Dates(string texte)
    {
        var dates = DateTexte().Matches(texte)
            .Select(m => Construire(m.Groups["a"].Value, m.Groups["m"].Value, m.Groups["j"].Value))
            .Concat(DateIso().Matches(texte).Select(m => Construire(m.Groups["a"].Value, m.Groups["m"].Value, m.Groups["j"].Value)))
            .Where(d => d is not null)
            .Select(d => d!.Value)
            .Distinct()
            .Order()
            .ToList();

        return dates.Count switch
        {
            0 => (null, null),
            1 => (null, dates[0]),
            _ => (dates[0], dates[^1]),
        };
    }

    private static DateOnly? Construire(string annee, string mois, string jour)
    {
        if (!int.TryParse(annee, CultureInfo.InvariantCulture, out var a) || !int.TryParse(jour, CultureInfo.InvariantCulture, out var j))
        {
            return null;
        }

        var m = _mois.TryGetValue(mois, out var nom) ? nom : int.TryParse(mois, CultureInfo.InvariantCulture, out var n) ? n : 0;
        return m is >= 1 and <= 12 && j >= 1 && j <= DateTime.DaysInMonth(a, m) && a is >= 2000 and <= 2100
            ? new DateOnly(a, m, j)
            : null;
    }

    private static bool EstCourriel(string texte) =>
        texte.Contains("Content-Type:", StringComparison.OrdinalIgnoreCase)
        && (texte.StartsWith("From:", StringComparison.OrdinalIgnoreCase)
            || texte.Contains("\nFrom:", StringComparison.OrdinalIgnoreCase)
            || texte.Contains("MIME-Version:", StringComparison.OrdinalIgnoreCase));

    /// <summary>Décode les parties texte et HTML d'un .eml (quoted-printable ou base64) et les met bout à bout.</summary>
    internal static string CorpsDuCourriel(string eml)
    {
        var resultat = new StringBuilder();
        foreach (var partie in Parties(eml))
        {
            var separation = partie.IndexOf("\n\n", StringComparison.Ordinal);
            if (separation < 0)
            {
                continue;
            }

            var entetes = partie[..separation];
            var type = Entete(entetes, "Content-Type") ?? "text/plain";
            if (!type.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var corps = partie[(separation + 2)..];
            var encodage = Entete(entetes, "Content-Transfer-Encoding")?.Trim().ToLowerInvariant();
            resultat.AppendLine(encodage switch
            {
                "quoted-printable" => DecoderQuotedPrintable(corps),
                "base64" => DecoderBase64(corps),
                _ => corps,
            });
        }

        return resultat.ToString();
    }

    private static IEnumerable<string> Parties(string eml)
    {
        var texte = eml.Replace("\r\n", "\n", StringComparison.Ordinal);
        var limite = Limite().Match(texte);
        if (!limite.Success)
        {
            yield return texte;
            yield break;
        }

        foreach (var partie in texte.Split("--" + limite.Groups[1].Value).Skip(1))
        {
            if (Limite().IsMatch(partie))
            {
                // Partie elle-même multipart (alternative dans mixed) : on la découpe à son tour.
                foreach (var sousPartie in Parties(partie.TrimStart('\n')))
                {
                    yield return sousPartie;
                }
            }
            else
            {
                yield return partie.TrimStart('\n');
            }
        }
    }

    private static string? Entete(string entetes, string nom)
    {
        var deplie = Regex.Replace(entetes, @"\n[ \t]+", " ");
        var m = Regex.Match(deplie, $@"(?im)^{Regex.Escape(nom)}:\s*(.+)$");
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static string DecoderQuotedPrintable(string texte)
    {
        var sansCoupures = texte.Replace("=\n", string.Empty, StringComparison.Ordinal);
        var octets = new List<byte>(sansCoupures.Length);
        for (var i = 0; i < sansCoupures.Length; i++)
        {
            if (sansCoupures[i] == '=' && i + 2 < sansCoupures.Length
                && byte.TryParse(sansCoupures.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                octets.Add(b);
                i += 2;
            }
            else
            {
                octets.AddRange(Encoding.UTF8.GetBytes(sansCoupures[i].ToString()));
            }
        }

        return Encoding.UTF8.GetString(octets.ToArray());
    }

    private static string DecoderBase64(string texte)
    {
        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(Regex.Replace(texte, @"\s+", string.Empty)));
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }

    /// <summary>Découpe le corps en lignes de texte ; dans du HTML, chaque lien garde son texte d'ancre.</summary>
    private static List<Ligne> EnLignes(string corps)
    {
        var html = corps.Contains("<a", StringComparison.OrdinalIgnoreCase) || corps.Contains("<br", StringComparison.OrdinalIgnoreCase);
        if (!html)
        {
            return corps.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n')
                .Select(l => l.Trim()).Where(l => l.Length > 0).Select(l => new Ligne(l, null)).ToList();
        }

        var sansScripts = Regex.Replace(corps, @"(?is)<(script|style)\b.*?</\1>", " ");
        // Un lien devient une ligne « URL » qui retient son texte d'ancre.
        var marque = Regex.Replace(
            sansScripts,
            @"(?is)<a\b[^>]*href\s*=\s*[""']([^""']+)[""'][^>]*>(.*?)</a>",
            m => $"\n\u0001{m.Groups[1].Value}\u0002{Regex.Replace(m.Groups[2].Value, "<[^>]+>", " ")}\n");
        var texte = Regex.Replace(marque, @"(?i)<(br|/p|/div|/tr|/li|/h\d)\b[^>]*>", "\n");
        texte = Regex.Replace(texte, "<[^>]+>", " ");

        var lignes = new List<Ligne>();
        foreach (var brute in texte.Split('\n'))
        {
            var ligne = WebUtility.HtmlDecode(brute).Trim();
            if (ligne.Length == 0)
            {
                continue;
            }

            if (ligne.StartsWith('\u0001') && ligne.IndexOf('\u0002') is var s and > 0)
            {
                lignes.Add(new Ligne(WebUtility.HtmlDecode(ligne[1..s]), Nettoyer(ligne[(s + 1)..])));
            }
            else
            {
                lignes.Add(new Ligne(Regex.Replace(ligne, @"\s+", " "), null));
            }
        }

        return lignes;
    }

    private static string? NettoyerUrl(string url)
    {
        var propre = url.TrimEnd('.', ',', ';', ')', '>', '"', '\'');
        if (!Uri.TryCreate(propre, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        var hote = uri.Host.ToLowerInvariant();
        if (!_domaines.Any(d => hote == d || hote.EndsWith("." + d, StringComparison.Ordinal)))
        {
            return null;
        }

        // Une offre a « offre » dans son chemin ou un numéro : les liens de désabonnement, d'aide ou d'accueil
        // du même domaine sont ignorés.
        var chemin = uri.PathAndQuery;
        return chemin.Contains("offre", StringComparison.OrdinalIgnoreCase) || ChiffresOffre().IsMatch(chemin) ? propre : null;
    }

    /// <summary>Textes de lien qui ne sont pas des titres d'offre (« Voir l'offre », « Se désabonner »…).</summary>
    private static bool EstGenerique(string texte)
    {
        var t = SansAccents(texte).ToLowerInvariant();
        string[] generiques = ["se desabonn", "voir", "postuler", "desabonn", "consulter", "cliquez", "ici", "gerer", "politique", "confidentialit", "accueil", "connexion", "plateforme"];
        return t.Length < 6 || generiques.Any(g => t.StartsWith(g, StringComparison.Ordinal));
    }

    private static string? Precedente(List<Ligne> lignes, int i) =>
        i > 0 && !Url().IsMatch(lignes[i - 1].Texte) ? Nettoyer(lignes[i - 1].Texte) : null;

    private static string? Suivante(List<Ligne> lignes, int i)
    {
        if (i + 1 >= lignes.Count || Url().IsMatch(lignes[i + 1].Texte))
        {
            return null;
        }

        var texte = Nettoyer(lignes[i + 1].Texte);
        return texte is null || DateTexte().IsMatch(texte) || DateIso().IsMatch(texte) ? null : texte;
    }

    private static string? Nettoyer(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        var t = Regex.Replace(texte, @"\s+", " ").Trim(' ', '-', '–', '•', ':', '|', '*');
        return t.Length == 0 ? null : t;
    }

    private static string Tronquer(string texte, int longueur) => texte.Length <= longueur ? texte : texte[..longueur].TrimEnd();

    private static string SansAccents(string texte)
    {
        var decompose = texte.Normalize(NormalizationForm.FormD);
        return new string(decompose.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    [GeneratedRegex(@"https?://[^\s<>""']+", RegexOptions.IgnoreCase)]
    private static partial Regex Url();

    [GeneratedRegex(@"(?i)\b(?:offre|numero|no|id)[=/:-]?(\d{4,})")]
    private static partial Regex Numero();

    [GeneratedRegex(@"\d{4,}")]
    private static partial Regex ChiffresOffre();

    [GeneratedRegex(@"(?i)boundary=""?([^"";\n]+)""?")]
    private static partial Regex Limite();

    [GeneratedRegex(@"(?i)\b(?<j>\d{1,2})(?:er)?\s+(?<m>janvier|f[ée]vrier|mars|avril|mai|juin|juillet|ao[uû]t|septembre|octobre|novembre|d[ée]cembre)\s+(?<a>\d{4})\b")]
    private static partial Regex DateTexte();

    [GeneratedRegex(@"\b(?<a>20\d{2})-(?<m>\d{2})-(?<j>\d{2})\b")]
    private static partial Regex DateIso();

    /// <summary>Ligne de texte, avec le texte d'ancre quand la ligne est un lien HTML.</summary>
    private sealed record Ligne(string Texte, string? Ancre);
}

/// <summary>Offre lue dans une alerte courriel.</summary>
/// <param name="Titre">Titre de l'emploi.</param>
/// <param name="Organisme">Organisme, ou « Gouvernement du Québec » s'il n'est pas lisible.</param>
/// <param name="CodeCorps">Corps d'emploi deviné d'après le titre.</param>
/// <param name="Url">Lien vers l'offre (domaine officiel).</param>
/// <param name="NumeroOffre">Numéro lu dans le lien, s'il y en a un.</param>
/// <param name="DebutInscription">Début de l'inscription, s'il est écrit.</param>
/// <param name="FinInscription">Date limite, si elle est écrite.</param>
public sealed record OffreLue(
    string Titre,
    string Organisme,
    string CodeCorps,
    string Url,
    string? NumeroOffre,
    DateOnly? DebutInscription,
    DateOnly? FinInscription);
