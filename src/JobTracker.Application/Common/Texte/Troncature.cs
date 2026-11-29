namespace JobTracker.Application.Common.Texte;

/// <summary>
/// Limite la longueur des textes envoyés au service d'IA (coût et taille de la requête maîtrisés).
/// </summary>
public static class Troncature
{
    /// <summary>
    /// Retourne au plus <paramref name="longueurMax"/> caractères de <paramref name="texte"/>
    /// (chaîne vide si le texte est <c>null</c>), sans couper une paire de substitution Unicode.
    /// </summary>
    public static string Tronquer(string? texte, int longueurMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(longueurMax);

        if (string.IsNullOrEmpty(texte))
        {
            return string.Empty;
        }

        if (texte.Length <= longueurMax)
        {
            return texte;
        }

        var longueur = longueurMax;
        if (longueur > 0 && char.IsHighSurrogate(texte[longueur - 1]))
        {
            longueur--;
        }

        return texte[..longueur];
    }
}
