using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.EnregistrerOffrePublique;

/// <summary>Crée ou modifie une offre, puis la retourne évaluée.</summary>
/// <exception cref="NotFoundException">Si l'offre à modifier n'existe pas.</exception>
public sealed class EnregistrerOffrePubliqueCommandHandler(
    IOffreFonctionPubliqueRepository repository,
    IUnitOfWork unitOfWork,
    EvaluationOffres evaluation) : IRequestHandler<EnregistrerOffrePubliqueCommand, OffreFonctionPubliqueDto>
{
    /// <inheritdoc />
    public async Task<OffreFonctionPubliqueDto> Handle(
        EnregistrerOffrePubliqueCommand request,
        CancellationToken cancellationToken)
    {
        OffreFonctionPublique offre;
        if (request.Id is { } id)
        {
            offre = await repository.ObtenirAsync(id, cancellationToken)
                ?? throw new NotFoundException("Offre de la fonction publique", id);
            offre.Modifier(
                request.Titre, request.Organisme, request.CodeCorps, request.Lieu, request.NumeroOffre, request.Url,
                request.DebutInscription, request.FinInscription, request.AnneesExperienceExigees, request.Exigences);
        }
        else
        {
            offre = OffreFonctionPublique.Creer(
                request.Titre, request.Organisme, request.CodeCorps, request.Lieu, request.NumeroOffre, request.Url,
                request.DebutInscription, request.FinInscription, request.AnneesExperienceExigees, request.Exigences);
            await repository.AjouterAsync(offre, cancellationToken);
        }

        await unitOfWork.SauvegarderAsync(cancellationToken);
        return EvaluationOffres.Evaluer(offre, await evaluation.ChargerAsync(cancellationToken));
    }
}
