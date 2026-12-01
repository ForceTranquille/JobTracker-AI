using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.GabaritCv.ObtenirGabaritCv;

/// <summary>Retourne le nom, la taille et la date du gabarit, sans charger le fichier.</summary>
public sealed class ObtenirGabaritCvQueryHandler(IGabaritCvRepository repository)
    : IRequestHandler<ObtenirGabaritCvQuery, GabaritCvDto?>
{
    /// <inheritdoc />
    public Task<GabaritCvDto?> Handle(ObtenirGabaritCvQuery request, CancellationToken cancellationToken) =>
        repository.ObtenirInfoAsync(cancellationToken);
}
