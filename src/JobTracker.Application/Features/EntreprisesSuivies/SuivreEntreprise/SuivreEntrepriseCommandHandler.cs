using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.EntreprisesSuivies.SuivreEntreprise;

/// <summary>Suit une entreprise (sans doublon : même nom normalisé).</summary>
public sealed class SuivreEntrepriseCommandHandler(IEntrepriseSuivieRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SuivreEntrepriseCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(SuivreEntrepriseCommand request, CancellationToken cancellationToken)
    {
        var nouvelle = EntrepriseSuivie.Creer(request.Nom);
        var cle = EntrepriseSuivie.Normaliser(nouvelle.Nom);

        var existante = (await repository.ListerAsync(cancellationToken))
            .FirstOrDefault(e => EntrepriseSuivie.Normaliser(e.Nom) == cle);
        if (existante is not null)
        {
            return existante.Id;
        }

        await repository.AjouterAsync(nouvelle, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return nouvelle.Id;
    }
}
