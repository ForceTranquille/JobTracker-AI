using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Competences.ListerCompetencesAApprendre;

/// <summary>
/// Requête qui retourne les compétences les plus demandées par les offres des candidatures en cours
/// et absentes du profil (liste vide s'il n'y a pas de profil).
/// </summary>
public sealed record ListerCompetencesAApprendreQuery : IRequest<IReadOnlyList<CompetenceAApprendreDto>>;
