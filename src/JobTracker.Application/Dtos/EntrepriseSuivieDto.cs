using JobTracker.Domain.Entities;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une entreprise suivie.
/// </summary>
public sealed record EntrepriseSuivieDto(Guid Id, string Nom, DateTime CreatedAtUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static EntrepriseSuivieDto FromEntity(EntrepriseSuivie entreprise)
    {
        ArgumentNullException.ThrowIfNull(entreprise);
        return new EntrepriseSuivieDto(entreprise.Id, entreprise.Nom, entreprise.CreatedAtUtc);
    }
}
