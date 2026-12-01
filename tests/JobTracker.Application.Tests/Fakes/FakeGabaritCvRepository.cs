using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt du gabarit de CV en mémoire.</summary>
public sealed class FakeGabaritCvRepository : IGabaritCvRepository
{
    /// <summary>Gabarit conservé en mémoire.</summary>
    public GabaritCv? Gabarit { get; set; }

    /// <inheritdoc />
    public Task<GabaritCv?> ObtenirAsync(CancellationToken cancellationToken = default) => Task.FromResult(Gabarit);

    /// <inheritdoc />
    public Task<GabaritCvDto?> ObtenirInfoAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<GabaritCvDto?>(Gabarit is null
            ? null
            : new GabaritCvDto(Gabarit.NomFichier, Gabarit.TailleOctets, Gabarit.UpdatedAtUtc ?? Gabarit.CreatedAtUtc));

    /// <inheritdoc />
    public Task AjouterAsync(GabaritCv gabarit, CancellationToken cancellationToken = default)
    {
        Gabarit = gabarit;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(GabaritCv gabarit)
    {
        if (ReferenceEquals(Gabarit, gabarit))
        {
            Gabarit = null;
        }
    }
}
