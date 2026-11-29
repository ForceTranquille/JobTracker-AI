using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Fourchette salariale, en lecture comme en saisie.
/// </summary>
/// <param name="Minimum">Borne inférieure, si connue.</param>
/// <param name="Maximum">Borne supérieure, si connue.</param>
/// <param name="Devise">Code ISO 4217 de trois lettres (ex. « CAD »).</param>
public sealed record SalaireDto(decimal? Minimum, decimal? Maximum, string Devise)
{
    /// <summary>Construit le DTO à partir de l'objet valeur.</summary>
    public static SalaireDto FromEntity(Salaire salaire)
    {
        ArgumentNullException.ThrowIfNull(salaire);
        return new SalaireDto(salaire.Minimum, salaire.Maximum, salaire.Devise);
    }
}
