using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JobTracker.Domain.Services;

/// <summary>
/// Empreinte d'une offre d'emploi (employeur + intitulé + ville) qui permet de reconnaître la même annonce
/// publiée sur plusieurs sources (Adzuna, Jooble, Guichet-Emplois, extension de navigateur…), même écrite un peu
/// différemment : accents, casse, ponctuation, « (H/F) », « Inc. », « hybride » ou « temps plein » n'y comptent pas.
/// </summary>
/// <param name="Cle">Employeur et intitulé normalisés, séparés par <c>|</c>.</param>
/// <param name="Ville">Ville normalisée (première partie du lieu), vide si inconnue.</param>
public sealed partial record SignatureOffre(string Cle, string Ville)
{
    private static readonly HashSet<string> _motsVidesTitre = new(StringComparer.Ordinal)
    {
        // Genre et ponctuation inclusive : « (H/F) », « développeur(se) », « (e) ».
        "h", "f", "m", "x", "e", "se", "euse", "homme", "femme",
        // Mode et type de poste : ils ne distinguent pas deux annonces du même emploi.
        "hybride", "hybrid", "remote", "teletravail", "distance", "presentiel", "onsite",
        "temps", "plein", "partiel", "full", "time", "part", "permanent", "permanente", "contrat", "contract",
        "cdi", "cdd", "urgent", "nouveau", "new", "poste", "job", "emploi",
        // Mots outils.
        "a", "au", "aux", "de", "du", "des", "la", "le", "les", "l", "d", "en", "et", "and", "the", "of", "in", "for",
        "pour",
    };

    private static readonly HashSet<string> _formesJuridiques = new(StringComparer.Ordinal)
    {
        "inc", "incorporated", "ltd", "limited", "ltee", "limitee", "llc", "llp", "lp", "corp", "corporation", "co",
        "cie", "compagnie", "sa", "sas", "sarl", "senc", "gmbh", "plc", "ag", "bv", "the",
    };

    private static readonly HashSet<string> _motsVidesVille = new(StringComparer.Ordinal)
    {
        "greater", "area", "region", "grand", "metropolitan", "ville", "de", "city", "of",
    };

    /// <summary>Employeurs inconnus : pas d'empreinte (deux offres « non précisées » ne sont pas la même).</summary>
    private static readonly HashSet<string> _employeursInconnus = new(StringComparer.Ordinal)
    {
        "entreprise non precisee", "confidentiel", "confidential", "anonyme", "anonymous", "employeur confidentiel",
    };

    /// <summary>
    /// Calcule l'empreinte ; <c>null</c> si l'employeur ou l'intitulé manquent (impossible de comparer).
    /// </summary>
    public static SignatureOffre? Calculer(string? titre, string? nomEntreprise, string? lieu)
    {
        var entrepriseBrute = Mots(nomEntreprise);
        if (_employeursInconnus.Contains(string.Join(' ', entrepriseBrute)))
        {
            return null;
        }

        var entreprise = string.Join(' ', entrepriseBrute.Where(m => !_formesJuridiques.Contains(m)));
        var poste = string.Join(' ', Mots(titre).Select(Masculin).Where(m => !_motsVidesTitre.Contains(m)));
        if (entreprise.Length == 0 || poste.Length == 0)
        {
            return null;
        }

        return new SignatureOffre($"{entreprise}|{poste}", NormaliserVille(lieu));
    }

    /// <summary>
    /// Vrai si les deux offres ont le même employeur et le même intitulé, dans la même ville (une ville inconnue
    /// est compatible avec toutes).
    /// </summary>
    public bool Correspond(SignatureOffre autre)
    {
        ArgumentNullException.ThrowIfNull(autre);
        return Cle == autre.Cle && (Ville.Length == 0 || autre.Ville.Length == 0 || Ville == autre.Ville);
    }

    private static string NormaliserVille(string? lieu)
    {
        if (string.IsNullOrWhiteSpace(lieu))
        {
            return string.Empty;
        }

        var premierePartie = SeparateurLieu().Split(lieu)[0];
        return string.Join(' ', Mots(premierePartie).Where(m => !_motsVidesVille.Contains(m)));
    }

    /// <summary>Forme féminine courante d'un intitulé ramenée au masculin (« développeuse » → « developpeur »).</summary>
    private static string Masculin(string mot) => mot switch
    {
        _ when mot.EndsWith("euse", StringComparison.Ordinal) => mot[..^4] + "eur",
        _ when mot.EndsWith("trice", StringComparison.Ordinal) => mot[..^5] + "teur",
        "ingenieure" => "ingenieur",
        _ => mot,
    };

    /// <summary>Texte en minuscules, sans accents, découpé en mots alphanumériques (langages protégés : C#, .NET…).</summary>
    private static List<string> Mots(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return [];
        }

        var minuscules = texte.ToLowerInvariant()
            .Replace("c#", " csharp ", StringComparison.Ordinal)
            .Replace("c++", " cpp ", StringComparison.Ordinal)
            .Replace("f#", " fsharp ", StringComparison.Ordinal)
            .Replace(".net", " dotnet ", StringComparison.Ordinal)
            .Replace(".js", "js", StringComparison.Ordinal);

        var decompose = minuscules.Normalize(NormalizationForm.FormD);
        var sansAccents = new StringBuilder(decompose.Length);
        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                sansAccents.Append(caractere);
            }
        }

        return NonAlphanumerique().Split(sansAccents.ToString())
            .Where(m => m.Length > 0)
            .ToList();
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumerique();

    [GeneratedRegex(@"[,(/|·]")]
    private static partial Regex SeparateurLieu();
}
