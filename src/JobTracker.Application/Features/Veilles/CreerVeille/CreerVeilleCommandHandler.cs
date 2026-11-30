using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Veilles.CreerVeille;

/// <summary>Crée une veille personnalisée et l'enregistre.</summary>
public sealed class CreerVeilleCommandHandler(IVeilleRepository veilleRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreerVeilleCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(CreerVeilleCommand request, CancellationToken cancellationToken)
    {
        var veille = Veille.Creer(request.Nom, request.MotsCles, request.Pays, request.Lieux, request.Active);

        await veilleRepository.AjouterAsync(veille, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return veille.Id;
    }
}
