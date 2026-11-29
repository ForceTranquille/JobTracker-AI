namespace JobTracker.Application.Dtos;

/// <summary>
/// Compétence absente du profil et demandée par des offres visées par des candidatures en cours.
/// </summary>
/// <param name="Nom">Nom de la compétence (tel qu'écrit dans la première offre rencontrée).</param>
/// <param name="NombreOffres">Nombre d'offres qui la demandent.</param>
public sealed record CompetenceAApprendreDto(string Nom, int NombreOffres);
