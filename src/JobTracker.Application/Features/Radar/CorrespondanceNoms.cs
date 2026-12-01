namespace JobTracker.Application.Features.Radar;

/// <summary>
/// Comparaison de noms d'entreprise déjà normalisés (<see cref="Domain.Entities.EntrepriseSuivie.Normaliser"/>) :
/// mêmes règles que <see cref="Domain.Entities.EntrepriseSuivie.Correspond"/>, sans renormaliser à chaque
/// comparaison (utile pour croiser des milliers de lignes).
/// </summary>
public static class CorrespondanceNoms
{
    /// <summary>Nombre maximal d'entreprises par demande de signaux.</summary>
    public const int MaxNoms = 200;

    /// <summary>Vrai si les noms sont égaux, ou si l'un contient l'autre comme suite de mots entiers.</summary>
    public static bool Correspondent(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0)
        {
            return false;
        }

        return a == b
            || $" {a} ".Contains($" {b} ", StringComparison.Ordinal)
            || $" {b} ".Contains($" {a} ", StringComparison.Ordinal);
    }
}
