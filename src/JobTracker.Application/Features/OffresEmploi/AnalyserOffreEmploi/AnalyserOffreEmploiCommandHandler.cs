using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.Texte;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.AnalyserOffreEmploi;

/// <summary>
/// Extrait les compétences de la description de l'offre avec <see cref="IServiceIa"/> et ajoute les nouvelles.
/// </summary>
/// <remarks>
/// Une compétence extraite est ignorée si l'offre contient déjà une compétence équivalente
/// (<see cref="ComparateurCompetences"/> : « ASP.NET Core » et « .NET » sont considérées identiques),
/// ou si son nom est vide ou trop long (règle du domaine). L'analyse peut donc être relancée sans créer de doublons.
/// </remarks>
/// <exception cref="NotFoundException">Si l'offre n'existe pas.</exception>
/// <exception cref="ServiceIaIndisponibleException">Si le service d'IA ne répond pas correctement.</exception>
public sealed class AnalyserOffreEmploiCommandHandler(
    IOffreEmploiRepository offreEmploiRepository,
    IServiceIa serviceIa,
    ActualisateurScores actualisateurScores,
    IUnitOfWork unitOfWork) : IRequestHandler<AnalyserOffreEmploiCommand, OffreEmploiDto>
{
    /// <summary>Longueur maximale de la description envoyée au service d'IA.</summary>
    public const int LongueurMaxDescription = 20_000;

    /// <inheritdoc />
    public async Task<OffreEmploiDto> Handle(AnalyserOffreEmploiCommand request, CancellationToken cancellationToken)
    {
        var offre = await offreEmploiRepository.ObtenirParIdAsync(request.OffreEmploiId, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreEmploi), request.OffreEmploiId);

        var extraites = await serviceIa.ExtraireCompetencesAsync(
            Troncature.Tronquer(offre.Description, LongueurMaxDescription),
            cancellationToken);

        foreach (var extraite in extraites)
        {
            if (extraite is null || string.IsNullOrWhiteSpace(extraite.Nom) || DejaPresente(offre, extraite.Nom))
            {
                continue;
            }

            try
            {
                offre.AjouterCompetence(CompetenceRequise.Creer(
                    extraite.Nom.Trim(),
                    extraite.Obligatoire ? ImportanceCompetence.Obligatoire : ImportanceCompetence.Souhaitee,
                    extraite.AnneesMinimum is >= 0 ? extraite.AnneesMinimum : null));
            }
            catch (DomainException)
            {
                // Nom trop long ou autre donnée invalide renvoyée par l'IA : la compétence est ignorée.
            }
        }

        // Nouvelles compétences : les scores déjà calculés pour cette offre suivent.
        await actualisateurScores.ActualiserPourOffreAsync(offre, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return OffreEmploiDto.FromEntity(offre);
    }

    private static bool DejaPresente(OffreEmploi offre, string nom) =>
        offre.Competences.Any(c => c.PorteLeNom(nom) || ComparateurCompetences.Correspond(c.Nom, nom));
}
