using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.GabaritCv.ObtenirFichierGabaritCv;

/// <summary>Retourne le fichier du gabarit du CV, ou <c>null</c> s'il n'y en a pas.</summary>
public sealed class ObtenirFichierGabaritCvQueryHandler(IGabaritCvRepository repository)
    : IRequestHandler<ObtenirFichierGabaritCvQuery, FichierGabaritCvDto?>
{
    /// <inheritdoc />
    public async Task<FichierGabaritCvDto?> Handle(ObtenirFichierGabaritCvQuery request, CancellationToken cancellationToken)
    {
        var gabarit = await repository.ObtenirAsync(cancellationToken);
        return gabarit is null ? null : new FichierGabaritCvDto(gabarit.NomFichier, gabarit.Contenu);
    }
}
