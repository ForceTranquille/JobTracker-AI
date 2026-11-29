using MediatR;

namespace JobTracker.Application.Features.Candidatures.GenererLettreMotivation;

/// <summary>
/// Commande qui fait rédiger par l'IA une lettre de motivation pour une candidature, à partir du profil
/// et de l'offre, puis l'enregistre sur la candidature. Retourne la lettre.
/// </summary>
/// <param name="CandidatureId">Candidature concernée.</param>
/// <param name="Ton">Ton souhaité, facultatif (ex. « formel », « chaleureux »).</param>
public sealed record GenererLettreMotivationCommand(Guid CandidatureId, string? Ton = null) : IRequest<string>;
