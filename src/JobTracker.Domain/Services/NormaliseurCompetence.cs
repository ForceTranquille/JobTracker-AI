using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JobTracker.Domain.Services;

/// <summary>
/// Ramène un nom de compétence à une forme canonique pour pouvoir comparer « C Sharp », « c# » et « C# 12 ».
/// </summary>
/// <remarks>
/// Étapes, dans l'ordre :
/// <list type="number">
/// <item>passage en minuscules (culture invariante) ;</item>
/// <item>suppression des accents (décomposition Unicode FormD, puis retrait des marques non espaçantes) ;</item>
/// <item>suppression des espaces au début et à la fin, et regroupement des espaces multiples ;</item>
/// <item>recherche dans la table des synonymes ;</item>
/// <item>sinon, retrait d'un numéro de version final précédé d'une espace (« Angular 17 » → « angular »,
/// « .NET 8 » → « .net »), seulement s'il reste au moins deux caractères, puis nouvelle recherche
/// dans la table des synonymes.</item>
/// </list>
/// L'espace est exigée avant la version pour ne pas abîmer des noms comme « EC2 », « S3 » ou « HTML5 ».
/// La table des synonymes est volontairement courte (une vingtaine d'entrées) : elle couvre les variantes les plus
/// fréquentes des offres québécoises en développement ; la similarité cosinus (<see cref="SimilariteCosinus"/>)
/// s'occupe des petites variations d'écriture restantes.
/// </remarks>
public static class NormaliseurCompetence
{
    private static readonly Regex _espaces = new(@"\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Numéro de version final précédé d'une espace : « 17 », « v2 », « 3.1 ».</summary>
    private static readonly Regex _versionFinale =
        new(@"\s+v?[0-9]+(?:\.[0-9]+)*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// Synonymes (forme normalisée → forme canonique). Les clés sont déjà en minuscules et sans accents.
    /// </summary>
    private static readonly Dictionary<string, string> _synonymes = new(StringComparer.Ordinal)
    {
        // C#
        ["c sharp"] = "c#",
        ["csharp"] = "c#",

        // Plateforme .NET (les versions, comme « .net 8 », sont retirées avant la recherche)
        ["asp.net core"] = ".net",
        [".net core"] = ".net",
        ["net core"] = ".net",
        ["dotnet"] = ".net",
        ["dot net"] = ".net",

        // ASP.NET « classique »
        ["asp.net mvc"] = "asp.net",

        // SQL Server
        ["ms sql"] = "sql server",
        ["mssql"] = "sql server",
        ["microsoft sql server"] = "sql server",

        // Web
        ["js"] = "javascript",
        ["ts"] = "typescript",
        ["angularjs"] = "angular",
        ["angular.js"] = "angular",

        // Entity Framework
        ["entity framework core"] = "entity framework",
        ["ef core"] = "entity framework",

        // DevOps et bases de données
        ["k8s"] = "kubernetes",
        ["cicd"] = "ci/cd",
        ["ci cd"] = "ci/cd",
        ["postgres"] = "postgresql",
    };

    /// <summary>
    /// Retourne la forme canonique d'un nom de compétence (chaîne vide si le nom est vide).
    /// </summary>
    /// <param name="nom">Nom saisi ou extrait d'une offre (ex. « ASP.NET Core », « Angular 17 »).</param>
    public static string Normaliser(string? nom)
    {
        if (string.IsNullOrWhiteSpace(nom))
        {
            return string.Empty;
        }

        var texte = RetirerDiacritiques(nom.ToLowerInvariant());
        texte = _espaces.Replace(texte, " ").Trim();

        if (_synonymes.TryGetValue(texte, out var canonique))
        {
            return canonique;
        }

        var sansVersion = _versionFinale.Replace(texte, string.Empty);
        if (sansVersion.Length >= 2 && !string.Equals(sansVersion, texte, StringComparison.Ordinal))
        {
            texte = sansVersion;
            if (_synonymes.TryGetValue(texte, out var canoniqueSansVersion))
            {
                return canoniqueSansVersion;
            }
        }

        return texte;
    }

    /// <summary>
    /// Retire les accents : « é » est décomposé en « e » + accent aigu combinant (FormD), puis l'accent est ignoré.
    /// </summary>
    private static string RetirerDiacritiques(string texte)
    {
        var decompose = texte.Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);

        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                resultat.Append(caractere);
            }
        }

        return resultat.ToString().Normalize(NormalizationForm.FormC);
    }
}
