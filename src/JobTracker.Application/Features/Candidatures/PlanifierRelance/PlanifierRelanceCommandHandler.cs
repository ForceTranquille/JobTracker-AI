using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.Temps;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.PlanifierRelance;

/// <summary>
/// Planifie une relance en comparant la date demandée à la date du jour fournie par <see cref="TimeProvider"/>.
/// </summary>
/// <exception cref="NotFoundException">Si la candidature n'existe pas.</exception>
/// <exception cref="Domain.Common.DomainException">Si la relance n'est pas permise ou si la date n'est pas future.</exception>
public sealed class PlanifierRelanceCommandHandler(
    ICandidatureRepository candidatureRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<PlanifierRelanceCommand>
{
    /// <inheritdoc />
    public async Task Handle(PlanifierRelanceCommand request, CancellationToken cancellationToken)
    {
        var candidature = await candidatureRepository.ObtenirParIdAsync(request.CandidatureId, cancellationToken)
            ?? throw new NotFoundException(nameof(Candidature), request.CandidatureId);

        candidature.PlanifierRelance(request.Date, timeProvider.Aujourdhui());

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
