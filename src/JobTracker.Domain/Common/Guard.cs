namespace JobTracker.Domain.Common;

/// <summary>
/// Clauses de garde utilisées par le domaine pour valider les données entrantes.
/// Chaque violation lève une <see cref="DomainException"/> avec un message en français.
/// </summary>
internal static class Guard
{
    /// <summary>
    /// Vérifie qu'une chaîne n'est ni nulle, ni vide, ni composée uniquement d'espaces.
    /// </summary>
    /// <returns>La valeur sans espaces superflus au début et à la fin.</returns>
    public static string AgainstNullOrWhiteSpace(string? value, string nomParametre)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"Le champ « {nomParametre} » est obligatoire.");
        }

        return value.Trim();
    }

    /// <summary>
    /// Vérifie qu'une chaîne obligatoire est renseignée et ne dépasse pas la longueur maximale.
    /// </summary>
    /// <returns>La valeur sans espaces superflus au début et à la fin.</returns>
    public static string AgainstNullOrWhiteSpace(string? value, string nomParametre, int longueurMax)
    {
        var valeur = AgainstNullOrWhiteSpace(value, nomParametre);
        return AgainstLongueurMax(valeur, longueurMax, nomParametre);
    }

    /// <summary>
    /// Vérifie qu'une chaîne ne dépasse pas la longueur maximale autorisée.
    /// </summary>
    public static string AgainstLongueurMax(string value, int longueurMax, string nomParametre)
    {
        if (value.Length > longueurMax)
        {
            throw new DomainException(
                $"Le champ « {nomParametre} » ne doit pas dépasser {longueurMax} caractères.");
        }

        return value;
    }

    /// <summary>
    /// Normalise une chaîne facultative : <c>null</c> si vide ou composée d'espaces, sinon la valeur nettoyée,
    /// dont la longueur est validée.
    /// </summary>
    public static string? Optionnel(string? value, string nomParametre, int longueurMax)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return AgainstLongueurMax(value.Trim(), longueurMax, nomParametre);
    }

    /// <summary>
    /// Vérifie qu'un entier n'est pas négatif.
    /// </summary>
    public static int AgainstNegative(int value, string nomParametre)
    {
        if (value < 0)
        {
            throw new DomainException($"Le champ « {nomParametre} » ne peut pas être négatif.");
        }

        return value;
    }

    /// <summary>
    /// Vérifie qu'un décimal n'est pas négatif.
    /// </summary>
    public static decimal AgainstNegative(decimal value, string nomParametre)
    {
        if (value < 0)
        {
            throw new DomainException($"Le champ « {nomParametre} » ne peut pas être négatif.");
        }

        return value;
    }

    /// <summary>
    /// Vérifie qu'un identifiant n'est pas <see cref="Guid.Empty"/>.
    /// </summary>
    public static Guid AgainstEmpty(Guid value, string nomParametre)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException($"L'identifiant « {nomParametre} » est obligatoire.");
        }

        return value;
    }

    /// <summary>
    /// Valide une URL facultative : si elle est fournie, elle doit être absolue et utiliser http ou https.
    /// </summary>
    /// <returns><c>null</c> si la valeur est vide, sinon l'URL nettoyée.</returns>
    public static string? UrlOptionnelle(string? value, string nomParametre, int longueurMax)
    {
        var valeur = Optionnel(value, nomParametre, longueurMax);
        if (valeur is null)
        {
            return null;
        }

        if (!Uri.TryCreate(valeur, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException(
                $"Le champ « {nomParametre} » doit être une URL absolue en http ou https.");
        }

        return valeur;
    }
}
