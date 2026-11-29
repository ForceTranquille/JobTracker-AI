using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.CollecterOffres;

/// <summary>
/// Commande qui interroge la source d'offres pour chaque couple mots-clés × lieu de la configuration
/// (<c>Offres:Collecte</c>), enregistre les offres jamais vues, en extrait les compétences et calcule leur score.
/// Lancée chaque jour par la collecte automatique, ou à la demande (« Actualiser maintenant »).
/// </summary>
public sealed record CollecterOffresCommand : IRequest<CollecteResultatDto>;
