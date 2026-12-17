using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.ListerDiplomes;

/// <summary>
/// Retourne les diplômes, du plus récent au plus ancien (ceux en cours, sans année, en tête), sans charger le contenu
/// des pièces.
/// </summary>
public sealed class ListerDiplomesQueryHandler(IDiplomeRepository repository)
    : IRequestHandler<ListerDiplomesQuery, DossierDiplomesDto>
{
    /// <inheritdoc />
    public async Task<DossierDiplomesDto> Handle(ListerDiplomesQuery request, CancellationToken cancellationToken)
    {
        var diplomes = await repository.ListerAsync(cancellationToken);
        var pieces = await repository.ListerPiecesAsync(diplomes.Select(d => d.Id).ToList(), cancellationToken);

        var dtos = diplomes
            .Select(d => DiplomeDto.Depuis(d, pieces.TryGetValue(d.Id, out var p) ? p : []))
            // Sans année : diplôme en cours, donc le plus récent.
            .OrderByDescending(d => d.AnneeObtention ?? int.MaxValue)
            .ThenByDescending(d => d.Niveau)
            .ThenBy(d => d.Titre, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new DossierDiplomesDto(
            dtos,
            dtos.Max(d => d.NiveauReconnu),
            dtos.Count(d => d.Manques.Count > 0));
    }
}
