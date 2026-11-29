using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Entreprises.CreerEntreprise;

/// <summary>
/// Crée une entreprise et l'enregistre.
/// </summary>
public sealed class CreerEntrepriseCommandHandler(
    IEntrepriseRepository entrepriseRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreerEntrepriseCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(CreerEntrepriseCommand request, CancellationToken cancellationToken)
    {
        var entreprise = Entreprise.Creer(request.Nom, request.Ville, request.Secteur, request.SiteWeb);

        await entrepriseRepository.AjouterAsync(entreprise, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return entreprise.Id;
    }
}
