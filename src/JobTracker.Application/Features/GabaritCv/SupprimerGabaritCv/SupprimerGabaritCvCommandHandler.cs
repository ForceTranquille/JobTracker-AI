using JobTracker.Application.Abstractions.Persistence;
using MediatR;

namespace JobTracker.Application.Features.GabaritCv.SupprimerGabaritCv;

/// <summary>Supprime le gabarit du CV s'il existe.</summary>
public sealed class SupprimerGabaritCvCommandHandler(IGabaritCvRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerGabaritCvCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerGabaritCvCommand request, CancellationToken cancellationToken)
    {
        var gabarit = await repository.ObtenirAsync(cancellationToken);
        if (gabarit is null)
        {
            return;
        }

        repository.Supprimer(gabarit);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
