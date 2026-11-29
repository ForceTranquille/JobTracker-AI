using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ModifierNotesCandidature;

/// <summary>
/// Remplace les notes personnelles d'une candidature.
/// </summary>
/// <exception cref="NotFoundException">Si la candidature n'existe pas.</exception>
public sealed class ModifierNotesCandidatureCommandHandler(
    ICandidatureRepository candidatureRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<ModifierNotesCandidatureCommand>
{
    /// <inheritdoc />
    public async Task Handle(ModifierNotesCandidatureCommand request, CancellationToken cancellationToken)
    {
        var candidature = await candidatureRepository.ObtenirParIdAsync(request.CandidatureId, cancellationToken)
            ?? throw new NotFoundException(nameof(Candidature), request.CandidatureId);

        candidature.ModifierNotes(request.Notes);

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
