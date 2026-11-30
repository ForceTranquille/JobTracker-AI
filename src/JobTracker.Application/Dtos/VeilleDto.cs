using JobTracker.Domain.Entities;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Représentation en lecture d'une veille personnalisée.
/// </summary>
/// <param name="Pays">Code du pays (ex. « ca »).</param>
/// <param name="Lieux">Villes recherchées ; vide pour tout le pays.</param>
public sealed record VeilleDto(
    Guid Id,
    string Nom,
    string MotsCles,
    string Pays,
    IReadOnlyList<string> Lieux,
    bool Active,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    /// <summary>Construit le DTO à partir de l'entité.</summary>
    public static VeilleDto FromEntity(Veille veille)
    {
        ArgumentNullException.ThrowIfNull(veille);
        return new VeilleDto(
            veille.Id,
            veille.Nom,
            veille.MotsCles,
            veille.Pays,
            veille.Lieux.ToList(),
            veille.Active,
            veille.CreatedAtUtc,
            veille.UpdatedAtUtc);
    }
}
