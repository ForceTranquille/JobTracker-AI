using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.Temps;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ChangerStatutCandidature;

/// <summary>
/// Change le statut d'une candidature à la date du jour fournie par <see cref="TimeProvider"/>.
/// </summary>
/// <exception cref="NotFoundException">Si la candidature n'existe pas.</exception>
/// <exception cref="Domain.Common.DomainException">Si la transition n'est pas autorisée.</exception>
public sealed class ChangerStatutCandidatureCommandHandler(
    ICandidatureRepository candidatureRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ChangerStatutCandidatureCommand>
{
    /// <inheritdoc />
    public async Task Handle(ChangerStatutCandidatureCommand request, CancellationToken cancellationToken)
    {
        var candidature = await candidatureRepository.ObtenirParIdAsync(request.CandidatureId, cancellationToken)
            ?? throw new NotFoundException(nameof(Candidature), request.CandidatureId);

        candidature.ChangerStatut(request.NouveauStatut, timeProvider.Aujourdhui(), request.Commentaire);

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
