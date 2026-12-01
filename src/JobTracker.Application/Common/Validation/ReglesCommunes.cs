namespace JobTracker.Application.Common.Validation;

/// <summary>
/// Prédicats réutilisables par les validateurs FluentValidation.
/// </summary>
public static class ReglesCommunes
{
    /// <summary>
    /// Longueur maximale d'un texte long (CV, description d'offre) : bien au-delà d'un vrai document,
    /// mais assez pour qu'une requête ne remplisse pas la base.
    /// </summary>
    public const int LongueurMaxTexteLong = 50_000;

    /// <summary>
    /// Vrai si la valeur est vide, ou si c'est une URL absolue en http ou https
    /// (même règle que le domaine).
    /// </summary>
    public static bool EstUrlHttpOptionnelle(string? valeur)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            return true;
        }

        return Uri.TryCreate(valeur.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>
    /// Vrai si aucun nom n'apparaît deux fois dans la séquence, sans tenir compte de la casse
    /// ni des espaces superflus. Une séquence <c>null</c> est considérée comme valide.
    /// </summary>
    public static bool NomsUniques(IEnumerable<string?>? noms)
    {
        if (noms is null)
        {
            return true;
        }

        var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var nom in noms)
        {
            if (string.IsNullOrWhiteSpace(nom))
            {
                continue;
            }

            if (!vus.Add(nom.Trim()))
            {
                return false;
            }
        }

        return true;
    }
}
