using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.ListerOffresSuggerees;

/// <summary>
/// Requête qui retourne les offres suggérées, de la meilleure correspondance à la moins bonne.
/// </summary>
/// <param name="Statut">Filtre sur le statut (<c>Nouvelle</c> par défaut) ; <c>null</c> pour toutes les offres.</param>
/// <param name="ScoreMin">Score minimal facultatif (0 à 100) ; les offres sans score sont alors exclues.</param>
public sealed record ListerOffresSuggereesQuery(
    StatutSuggestion? Statut = StatutSuggestion.Nouvelle,
    int? ScoreMin = null) : IRequest<IReadOnlyList<OffreSuggereeDto>>;
