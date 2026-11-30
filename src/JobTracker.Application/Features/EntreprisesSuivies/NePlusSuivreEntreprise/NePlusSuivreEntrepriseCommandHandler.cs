using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.EntreprisesSuivies.NePlusSuivreEntreprise;

/// <summary>Retire une entreprise des entreprises suivies.</summary>
/// <exception cref="NotFoundException">Si l'entreprise suivie n'existe pas.</exception>
public sealed class NePlusSuivreEntrepriseCommandHandler(IEntrepriseSuivieRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<NePlusSuivreEntrepriseCommand>
{
    /// <inheritdoc />
    public async Task Handle(NePlusSuivreEntrepriseCommand request, CancellationToken cancellationToken)
    {
        var entreprise = await repository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseSuivie), request.Id);

        repository.Supprimer(entreprise);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
