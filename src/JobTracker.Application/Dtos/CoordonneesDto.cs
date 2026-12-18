using JobTracker.Domain.Entities;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Coordonnées du candidat, placées en tête du CV adapté. Tous les champs sont facultatifs.
/// </summary>
/// <param name="Courriel">Courriel où le joindre.</param>
/// <param name="Telephone">Numéro de téléphone, dans la forme voulue sur le CV.</param>
/// <param name="Localite">Ville et province, ex. « Sainte-Julienne, QC ».</param>
/// <param name="LinkedIn">Adresse du profil LinkedIn (http ou https).</param>
/// <param name="SiteWeb">Portfolio ou GitHub (http ou https).</param>
public sealed record CoordonneesDto(
    string? Courriel = null,
    string? Telephone = null,
    string? Localite = null,
    string? LinkedIn = null,
    string? SiteWeb = null)
{
    /// <summary>Construit le DTO à partir du profil.</summary>
    public static CoordonneesDto FromEntity(Profil profil)
    {
        ArgumentNullException.ThrowIfNull(profil);
        return new CoordonneesDto(profil.Courriel, profil.Telephone, profil.Localite, profil.LinkedIn, profil.SiteWeb);
    }
}
