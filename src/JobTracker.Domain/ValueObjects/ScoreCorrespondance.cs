using JobTracker.Domain.Common;

namespace JobTracker.Domain.ValueObjects;

/// <summary>
/// Résultat de l'analyse de correspondance entre un profil et une offre d'emploi.
/// </summary>
public sealed record ScoreCorrespondance
{
    /// <summary>Valeur minimale d'un score.</summary>
    public const int ValeurMin = 0;

    /// <summary>Valeur maximale d'un score.</summary>
    public const int ValeurMax = 100;

    private ScoreCorrespondance(
        int valeur,
        IReadOnlyList<string> pointsForts,
        IReadOnlyList<string> manques,
        DateTime calculeLeUtc)
    {
        Valeur = valeur;
        PointsForts = pointsForts;
        Manques = manques;
        CalculeLeUtc = calculeLeUtc;
    }

    /// <summary>Score de 0 à 100.</summary>
    public int Valeur { get; }

    /// <summary>Éléments du profil qui correspondent bien à l'offre.</summary>
    public IReadOnlyList<string> PointsForts { get; }

    /// <summary>Exigences de l'offre absentes du profil.</summary>
    public IReadOnlyList<string> Manques { get; }

    /// <summary>Moment (UTC) où le score a été calculé.</summary>
    public DateTime CalculeLeUtc { get; }

    /// <summary>
    /// Crée un score validé. Les éléments vides des listes sont ignorés.
    /// </summary>
    /// <exception cref="DomainException">Si la valeur n'est pas comprise entre 0 et 100.</exception>
    public static ScoreCorrespondance Creer(
        int valeur,
        IEnumerable<string>? pointsForts,
        IEnumerable<string>? manques,
        DateTime calculeLeUtc)
    {
        if (valeur is < ValeurMin or > ValeurMax)
        {
            throw new DomainException(
                $"Le score de correspondance doit être compris entre {ValeurMin} et {ValeurMax}.");
        }

        return new ScoreCorrespondance(valeur, Nettoyer(pointsForts), Nettoyer(manques), calculeLeUtc);
    }

    /// <summary>
    /// Égalité par valeur, y compris le contenu des listes (et non leur référence).
    /// </summary>
    public bool Equals(ScoreCorrespondance? other) =>
        other is not null
        && Valeur == other.Valeur
        && CalculeLeUtc == other.CalculeLeUtc
        && PointsForts.SequenceEqual(other.PointsForts)
        && Manques.SequenceEqual(other.Manques);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Valeur, CalculeLeUtc, PointsForts.Count, Manques.Count);

    private static IReadOnlyList<string> Nettoyer(IEnumerable<string>? elements) =>
        (elements ?? Enumerable.Empty<string>())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .ToList()
            .AsReadOnly();
}
