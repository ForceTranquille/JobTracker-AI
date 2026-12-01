using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;
using Gabarit = JobTracker.Domain.Entities.GabaritCv;

namespace JobTracker.Application.Features.GabaritCv.DefinirGabaritCv;

/// <summary>Enregistre le gabarit du CV, ou remplace celui qui existe déjà.</summary>
/// <exception cref="Domain.Common.DomainException">Si le fichier n'est pas un document Word valide.</exception>
public sealed class DefinirGabaritCvCommandHandler(IGabaritCvRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DefinirGabaritCvCommand, GabaritCvDto>
{
    /// <inheritdoc />
    public async Task<GabaritCvDto> Handle(DefinirGabaritCvCommand request, CancellationToken cancellationToken)
    {
        var gabarit = await repository.ObtenirAsync(cancellationToken);
        if (gabarit is null)
        {
            gabarit = Gabarit.Creer(request.NomFichier, request.Contenu);
            await repository.AjouterAsync(gabarit, cancellationToken);
        }
        else
        {
            gabarit.Remplacer(request.NomFichier, request.Contenu);
        }

        await unitOfWork.SauvegarderAsync(cancellationToken);
        return new GabaritCvDto(gabarit.NomFichier, gabarit.TailleOctets, gabarit.UpdatedAtUtc ?? gabarit.CreatedAtUtc);
    }
}
