using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.CapturerOffre;

/// <summary>
/// Commande envoyée par l'extension de navigateur : enregistre l'offre affichée dans l'onglet parmi les offres
/// suggérées, avec ses compétences et son score. Retourne l'offre, ou celle déjà capturée à la même adresse.
/// </summary>
/// <param name="Titre">Intitulé du poste.</param>
/// <param name="Url">Adresse de l'annonce (http ou https).</param>
/// <param name="NomEntreprise">Employeur, s'il a été trouvé sur la page.</param>
/// <param name="Description">Texte de l'annonce (sert à l'analyse IA ; un extrait est conservé).</param>
/// <param name="Lieu">Lieu de travail, s'il est connu.</param>
/// <param name="DatePublication">Date de publication, si la page la donne.</param>
/// <param name="SalaireMin">Salaire annuel minimal annoncé, s'il est connu.</param>
/// <param name="SalaireMax">Salaire annuel maximal annoncé, s'il est connu.</param>
public sealed record CapturerOffreCommand(
    string Titre,
    string Url,
    string? NomEntreprise = null,
    string? Description = null,
    string? Lieu = null,
    DateOnly? DatePublication = null,
    decimal? SalaireMin = null,
    decimal? SalaireMax = null) : IRequest<CaptureOffreResultatDto>;
