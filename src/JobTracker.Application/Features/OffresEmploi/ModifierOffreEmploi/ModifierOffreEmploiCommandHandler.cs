using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.ModifierOffreEmploi;

/// <summary>
/// Modifie une offre d'emploi existante et l'enregistre.
/// </summary>
/// <remarks>
/// Les scores déjà calculés des candidatures liées sont remis à jour dans la même transaction
/// (<see cref="ActualisateurScores"/>).
/// </remarks>
/// <exception cref="NotFoundException">Si l'offre ou l'entreprise n'existe pas.</exception>
public sealed class ModifierOffreEmploiCommandHandler(
    IEntrepriseRepository entrepriseRepository,
    IOffreEmploiRepository offreEmploiRepository,
    ActualisateurScores actualisateurScores,
    IUnitOfWork unitOfWork) : IRequestHandler<ModifierOffreEmploiCommand, OffreEmploiDto>
{
    /// <inheritdoc />
    public async Task<OffreEmploiDto> Handle(ModifierOffreEmploiCommand request, CancellationToken cancellationToken)
    {
        var offre = await offreEmploiRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreEmploi), request.Id);

        if (offre.EntrepriseId != request.EntrepriseId
            && !await entrepriseRepository.ExisteAsync(request.EntrepriseId, cancellationToken))
        {
            throw new NotFoundException(nameof(Entreprise), request.EntrepriseId);
        }

        var salaire = request.Salaire is null
            ? null
            : Salaire.Creer(request.Salaire.Minimum, request.Salaire.Maximum, request.Salaire.Devise);

        offre.Modifier(
            request.Titre,
            request.Description,
            request.EntrepriseId,
            request.TypeEmploi,
            request.ModeTravail,
            request.Url,
            request.Localisation,
            request.DatePublication);
        offre.DefinirSalaire(salaire);

        if (request.Competences is not null)
        {
            offre.RemplacerCompetences(request.Competences.Select(
                c => CompetenceRequise.Creer(c.Nom, c.Importance, c.AnneesMinimum)));
        }

        await actualisateurScores.ActualiserPourOffreAsync(offre, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return OffreEmploiDto.FromEntity(offre);
    }
}
