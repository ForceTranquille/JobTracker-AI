using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.AnnulerRelance;

/// <summary>
/// Annule la relance planifiée d'une candidature.
/// </summary>
/// <exception cref="NotFoundException">Si la candidature n'existe pas.</exception>
public sealed class AnnulerRelanceCommandHandler(
    ICandidatureRepository candidatureRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<AnnulerRelanceCommand>
{
    /// <inheritdoc />
    public async Task Handle(AnnulerRelanceCommand request, CancellationToken cancellationToken)
    {
        var candidature = await candidatureRepository.ObtenirParIdAsync(request.CandidatureId, cancellationToken)
            ?? throw new NotFoundException(nameof(Candidature), request.CandidatureId);

        candidature.AnnulerRelance();

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
