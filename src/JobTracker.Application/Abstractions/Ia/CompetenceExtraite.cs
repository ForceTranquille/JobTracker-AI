namespace JobTracker.Application.Abstractions.Ia;

/// <summary>
/// Compétence détectée dans un texte par le service d'IA.
/// </summary>
/// <param name="Nom">Nom de la compétence (ex. « C# »).</param>
/// <param name="Obligatoire">Indique si la compétence est exigée (et non simplement souhaitée).</param>
/// <param name="AnneesMinimum">Nombre minimal d'années d'expérience demandé, s'il est précisé.</param>
public sealed record CompetenceExtraite(string Nom, bool Obligatoire, int? AnneesMinimum);
