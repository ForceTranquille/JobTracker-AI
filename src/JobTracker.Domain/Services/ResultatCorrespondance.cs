namespace JobTracker.Domain.Services;

/// <summary>
/// Résultat brut du calcul de correspondance, avant sa conversion en <c>ScoreCorrespondance</c> horodaté.
/// </summary>
/// <param name="Valeur">Score de 0 à 100.</param>
/// <param name="PointsForts">Exigences satisfaites (ex. « C# (obligatoire) »).</param>
/// <param name="Manques">
/// Exigences absentes du profil (ex. « Kubernetes (obligatoire) ») ou satisfaites partiellement
/// (ex. « C# : 5 ans demandés, 3 ans au profil »).
/// </param>
/// <param name="CompetencesManquantes">Noms bruts des compétences absentes du profil (liste « à apprendre »).</param>
public sealed record ResultatCorrespondance(
    int Valeur,
    IReadOnlyList<string> PointsForts,
    IReadOnlyList<string> Manques,
    IReadOnlyList<string> CompetencesManquantes);
