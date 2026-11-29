using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.CreerCandidature;

/// <summary>
/// Crée une candidature pour une offre existante et l'enregistre.
/// </summary>
/// <exception cref="NotFoundException">Si l'offre d'emploi n'existe pas.</exception>
public sealed class CreerCandidatureCommandHandler(
    IOffreEmploiRepository offreEmploiRepository,
    ICandidatureRepository candidatureRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreerCandidatureCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(CreerCandidatureCommand request, CancellationToken cancellationToken)
    {
        if (!await offreEmploiRepository.ExisteAsync(request.OffreEmploiId, cancellationToken))
        {
            throw new NotFoundException(nameof(OffreEmploi), request.OffreEmploiId);
        }

        var candidature = Candidature.Creer(request.OffreEmploiId);
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            candidature.ModifierNotes(request.Notes);
        }

        await candidatureRepository.AjouterAsync(candidature, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return candidature.Id;
    }
}
