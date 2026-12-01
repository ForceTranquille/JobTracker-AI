using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IGabaritCvRepository"/> (au plus un gabarit).</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class GabaritCvRepository(JobTrackerDbContext context) : IGabaritCvRepository
{
    /// <inheritdoc />
    public Task<GabaritCv?> ObtenirAsync(CancellationToken cancellationToken = default) =>
        context.GabaritsCv
            .OrderBy(g => g.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    /// <remarks>Projection : la colonne du fichier n'est pas lue.</remarks>
    public Task<GabaritCvDto?> ObtenirInfoAsync(CancellationToken cancellationToken = default) =>
        context.GabaritsCv
            .AsNoTracking()
            .OrderBy(g => g.CreatedAtUtc)
            .Select(g => new GabaritCvDto(g.NomFichier, g.TailleOctets, g.UpdatedAtUtc ?? g.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task AjouterAsync(GabaritCv gabarit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gabarit);
        context.GabaritsCv.Add(gabarit);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Supprimer(GabaritCv gabarit)
    {
        ArgumentNullException.ThrowIfNull(gabarit);
        context.GabaritsCv.Remove(gabarit);
    }
}
