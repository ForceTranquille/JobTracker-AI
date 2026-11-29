using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'un score de correspondance profil / offre.
/// </summary>
public sealed record ScoreCorrespondanceDto(
    int Valeur,
    IReadOnlyList<string> PointsForts,
    IReadOnlyList<string> Manques,
    DateTime CalculeLeUtc)
{
    /// <summary>Construit le DTO à partir de l'objet valeur.</summary>
    public static ScoreCorrespondanceDto FromEntity(ScoreCorrespondance score)
    {
        ArgumentNullException.ThrowIfNull(score);
        return new ScoreCorrespondanceDto(score.Valeur, score.PointsForts, score.Manques, score.CalculeLeUtc);
    }
}
