using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.CalculerScore;

/// <summary>
/// Calcule le score avec <see cref="CalculateurCorrespondance"/> (déterministe, sans IA), l'horodate avec
/// <see cref="TimeProvider"/> et l'enregistre sur la candidature.
/// </summary>
/// <exception cref="NotFoundException">Si la candidature ou son offre n'existe pas.</exception>
/// <exception cref="ValidationApplicationException">Si aucun profil n'a encore été créé (clé « Profil »).</exception>
public sealed class CalculerScoreCandidatureCommandHandler(
    ICandidatureRepository candidatureRepository,
    IOffreEmploiRepository offreEmploiRepository,
    IProfilRepository profilRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<CalculerScoreCandidatureCommand, ScoreCorrespondanceDto>
{
    /// <inheritdoc />
    public async Task<ScoreCorrespondanceDto> Handle(
        CalculerScoreCandidatureCommand request,
        CancellationToken cancellationToken)
    {
        var candidature = await candidatureRepository.ObtenirParIdAsync(request.CandidatureId, cancellationToken)
            ?? throw new NotFoundException(nameof(Candidature), request.CandidatureId);

        var offre = await offreEmploiRepository.ObtenirParIdAsync(candidature.OffreEmploiId, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreEmploi), candidature.OffreEmploiId);

        var profil = await profilRepository.ObtenirAsync(cancellationToken)
            ?? throw new ValidationApplicationException(new Dictionary<string, string[]>
            {
                [nameof(Profil)] = ["Créez votre profil avant de calculer un score."],
            });

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);
        var score = ScoreCorrespondance.Creer(
            resultat.Valeur,
            resultat.PointsForts,
            resultat.Manques,
            timeProvider.GetUtcNow().UtcDateTime);

        candidature.EnregistrerScore(score);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return ScoreCorrespondanceDto.FromEntity(score);
    }
}
