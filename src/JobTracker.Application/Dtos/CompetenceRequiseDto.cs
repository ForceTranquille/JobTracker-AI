using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Compétence demandée par une offre d'emploi, en lecture comme en saisie.
/// </summary>
public sealed record CompetenceRequiseDto(string Nom, ImportanceCompetence Importance, int? AnneesMinimum)
{
    /// <summary>Construit le DTO à partir de l'objet valeur.</summary>
    public static CompetenceRequiseDto FromEntity(CompetenceRequise competence)
    {
        ArgumentNullException.ThrowIfNull(competence);
        return new CompetenceRequiseDto(competence.Nom, competence.Importance, competence.AnneesMinimum);
    }
}
