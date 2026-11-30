using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Veilles.ModifierVeille;

/// <summary>Modifie une veille existante.</summary>
/// <exception cref="NotFoundException">Si la veille n'existe pas.</exception>
public sealed class ModifierVeilleCommandHandler(IVeilleRepository veilleRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<ModifierVeilleCommand>
{
    /// <inheritdoc />
    public async Task Handle(ModifierVeilleCommand request, CancellationToken cancellationToken)
    {
        var veille = await veilleRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Veille), request.Id);

        veille.Modifier(request.Nom, request.MotsCles, request.Pays, request.Lieux, request.Active);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
