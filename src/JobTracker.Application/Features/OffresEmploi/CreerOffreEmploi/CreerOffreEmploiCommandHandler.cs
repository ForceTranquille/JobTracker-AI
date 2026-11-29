using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.CreerOffreEmploi;

/// <summary>
/// Crée une offre d'emploi pour une entreprise existante et l'enregistre.
/// </summary>
/// <exception cref="NotFoundException">Si l'entreprise n'existe pas.</exception>
public sealed class CreerOffreEmploiCommandHandler(
    IEntrepriseRepository entrepriseRepository,
    IOffreEmploiRepository offreEmploiRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreerOffreEmploiCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(CreerOffreEmploiCommand request, CancellationToken cancellationToken)
    {
        if (!await entrepriseRepository.ExisteAsync(request.EntrepriseId, cancellationToken))
        {
            throw new NotFoundException(nameof(Entreprise), request.EntrepriseId);
        }

        var salaire = request.Salaire is null
            ? null
            : Salaire.Creer(request.Salaire.Minimum, request.Salaire.Maximum, request.Salaire.Devise);

        var offre = OffreEmploi.Creer(
            request.Titre,
            request.Description,
            request.EntrepriseId,
            request.TypeEmploi,
            request.ModeTravail,
            request.Url,
            request.Localisation,
            salaire,
            request.DatePublication);

        if (request.Competences is not null)
        {
            foreach (var competence in request.Competences)
            {
                offre.AjouterCompetence(
                    CompetenceRequise.Creer(competence.Nom, competence.Importance, competence.AnneesMinimum));
            }
        }

        await offreEmploiRepository.AjouterAsync(offre, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return offre.Id;
    }
}
