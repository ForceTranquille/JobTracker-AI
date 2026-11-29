using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.CalculerScore;

/// <summary>
/// Commande qui calcule (ou recalcule) le score de correspondance entre le profil et l'offre d'une candidature,
/// puis l'enregistre sur la candidature. Retourne le score.
/// </summary>
/// <param name="CandidatureId">Candidature concernée.</param>
public sealed record CalculerScoreCandidatureCommand(Guid CandidatureId) : IRequest<ScoreCorrespondanceDto>;
