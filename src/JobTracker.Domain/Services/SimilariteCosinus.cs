namespace JobTracker.Domain.Services;

/// <summary>
/// Similarité cosinus entre deux noms de compétences, calculée sur leurs trigrammes de caractères.
/// </summary>
/// <remarks>
/// <para>
/// <b>Idée.</b> Chaque nom devient un vecteur : chaque dimension est un trigramme (suite de trois caractères)
/// et sa valeur est le nombre d'occurrences de ce trigramme. Le nom est entouré d'une espace de chaque côté
/// pour que le début et la fin comptent : « java » donne « ␣ja », « jav », « ava », « va␣ ».
/// </para>
/// <para>
/// <b>Formule.</b> cos(a, b) = (a · b) / (‖a‖ × ‖b‖), où a · b = Σ aᵢ·bᵢ est le produit scalaire
/// (seuls les trigrammes communs y contribuent) et ‖a‖ = √(Σ aᵢ²) la norme euclidienne. Les comptes étant
/// positifs, le résultat est compris entre 0 (aucun trigramme commun) et 1 (même direction : mêmes proportions).
/// </para>
/// <para>
/// <b>Exemple.</b> « java » (4 trigrammes) et « javascript » (10 trigrammes) en partagent 3 :
/// cos = 3 / (√4 × √10) ≈ 0,47 — ce ne sont pas la même compétence.
/// « microservice » (12) et « microservices » (13) en partagent 11 : cos = 11 / √(12 × 13) ≈ 0,88.
/// </para>
/// </remarks>
public static class SimilariteCosinus
{
    /// <summary>
    /// Compte les trigrammes de caractères de <c>" " + texte + " "</c> (texte utilisé tel quel, sans normalisation).
    /// </summary>
    /// <returns>Dictionnaire trigramme → nombre d'occurrences ; vide si le texte est vide.</returns>
    public static Dictionary<string, int> Trigrammes(string? texte)
    {
        var trigrammes = new Dictionary<string, int>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(texte))
        {
            return trigrammes;
        }

        var borde = " " + texte + " ";
        for (var i = 0; i + 3 <= borde.Length; i++)
        {
            var trigramme = borde.Substring(i, 3);
            trigrammes[trigramme] = trigrammes.TryGetValue(trigramme, out var nombre) ? nombre + 1 : 1;
        }

        return trigrammes;
    }

    /// <summary>
    /// Calcule la similarité cosinus des deux noms, après normalisation (<see cref="NormaliseurCompetence"/>).
    /// </summary>
    /// <returns>
    /// Une valeur entre 0 et 1 : 0 si l'un des noms est vide, 1 si les formes normalisées sont identiques.
    /// </returns>
    public static double Calculer(string? a, string? b)
    {
        var normaliseA = NormaliseurCompetence.Normaliser(a);
        var normaliseB = NormaliseurCompetence.Normaliser(b);

        if (normaliseA.Length == 0 || normaliseB.Length == 0)
        {
            return 0;
        }

        if (string.Equals(normaliseA, normaliseB, StringComparison.Ordinal))
        {
            return 1;
        }

        var vecteurA = Trigrammes(normaliseA);
        var vecteurB = Trigrammes(normaliseB);

        double produitScalaire = 0;
        foreach (var (trigramme, nombreA) in vecteurA)
        {
            if (vecteurB.TryGetValue(trigramme, out var nombreB))
            {
                produitScalaire += (double)nombreA * nombreB;
            }
        }

        if (produitScalaire == 0)
        {
            return 0;
        }

        // Le Math.Clamp absorbe les erreurs d'arrondi (ex. 1,0000000000000002).
        return Math.Clamp(produitScalaire / (Norme(vecteurA) * Norme(vecteurB)), 0, 1);
    }

    /// <summary>Norme euclidienne ‖v‖ = √(Σ vᵢ²).</summary>
    private static double Norme(Dictionary<string, int> vecteur) =>
        Math.Sqrt(vecteur.Values.Sum(n => (double)n * n));
}
