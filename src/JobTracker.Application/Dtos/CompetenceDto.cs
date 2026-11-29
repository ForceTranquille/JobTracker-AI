using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Compétence du candidat, en lecture comme en saisie.
/// </summary>
public sealed record CompetenceDto(string Nom, int AnneesExperience)
{
    /// <summary>Construit le DTO à partir de l'objet valeur.</summary>
    public static CompetenceDto FromEntity(Competence competence)
    {
        ArgumentNullException.ThrowIfNull(competence);
        return new CompetenceDto(competence.Nom, competence.AnneesExperience);
    }
}
