using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Profils.CreerOuMettreAJourProfil;

/// <summary>
/// Commande qui crée le profil s'il n'existe pas encore, ou le met à jour sinon.
/// Retourne l'identifiant du profil.
/// </summary>
/// <param name="Competences">
/// Compétences du candidat. À la mise à jour, elles remplacent entièrement les compétences existantes ;
/// <c>null</c> laisse les compétences inchangées.
/// </param>
/// <param name="Coordonnees">
/// Coordonnées placées en tête du CV adapté. Elles remplacent les coordonnées existantes ; <c>null</c> les laisse
/// inchangées.
/// </param>
public sealed record CreerOuMettreAJourProfilCommand(
    string NomComplet,
    string Titre,
    string ResumeCv,
    int AnneesExperience,
    IReadOnlyList<CompetenceDto>? Competences = null,
    CoordonneesDto? Coordonnees = null) : IRequest<Guid>;
