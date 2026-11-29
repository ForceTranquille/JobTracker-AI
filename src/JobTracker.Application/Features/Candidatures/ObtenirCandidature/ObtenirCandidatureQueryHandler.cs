using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.Temps;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ObtenirCandidature;

/// <summary>
/// Retourne la candidature demandée, avec les indicateurs calculés à la date du jour.
/// </summary>
/// <exception cref="NotFoundException">Si la candidature n'existe pas.</exception>
public sealed class ObtenirCandidatureQueryHandler(
    ICandidatureRepository candidatureRepository,
    TimeProvider timeProvider) : IRequestHandler<ObtenirCandidatureQuery, CandidatureDto>
{
    /// <inheritdoc />
    public async Task<CandidatureDto> Handle(ObtenirCandidatureQuery request, CancellationToken cancellationToken)
    {
        var candidature = await candidatureRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Candidature), request.Id);

        return CandidatureDto.FromEntity(candidature, timeProvider.Aujourdhui());
    }
}
