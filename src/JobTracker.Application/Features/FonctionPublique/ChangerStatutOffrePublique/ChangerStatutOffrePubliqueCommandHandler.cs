using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.Temps;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.ChangerStatutOffrePublique;

/// <summary>Change le statut de l'offre et la retourne évaluée.</summary>
/// <exception cref="NotFoundException">Si l'offre n'existe pas.</exception>
public sealed class ChangerStatutOffrePubliqueCommandHandler(
    IOffreFonctionPubliqueRepository repository,
    IUnitOfWork unitOfWork,
    EvaluationOffres evaluation,
    TimeProvider temps) : IRequestHandler<ChangerStatutOffrePubliqueCommand, OffreFonctionPubliqueDto>
{
    /// <inheritdoc />
    public async Task<OffreFonctionPubliqueDto> Handle(
        ChangerStatutOffrePubliqueCommand request,
        CancellationToken cancellationToken)
    {
        var offre = await repository.ObtenirAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Offre de la fonction publique", request.Id);

        switch (request.Statut)
        {
            case StatutOffrePublique.CandidatureEnvoyee:
                offre.MarquerCandidatureEnvoyee(request.DateCandidature ?? temps.Aujourdhui());
                break;
            case StatutOffrePublique.Ecartee:
                offre.Ecarter();
                break;
            case StatutOffrePublique.AEtudier:
                offre.RemettreALEtude();
                break;
            default:
                throw new ValidationApplicationException(
                    new Dictionary<string, string[]> { ["statut"] = ["Statut inconnu."] });
        }

        await unitOfWork.SauvegarderAsync(cancellationToken);
        return EvaluationOffres.Evaluer(offre, await evaluation.ChargerAsync(cancellationToken));
    }
}
