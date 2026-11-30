using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Referentiels;
using MediatR;

namespace JobTracker.Application.Features.Veilles.ListerPays;

/// <summary>
/// Retourne les pays de <see cref="PaysRecherche"/> dans l'ordre de la liste, chacun avec les sources configurées
/// (<see cref="IFournisseurOffres.PrendEnCharge"/>) qui savent y chercher.
/// </summary>
public sealed class ListerPaysRechercheQueryHandler(IEnumerable<IFournisseurOffres> fournisseurs)
    : IRequestHandler<ListerPaysRechercheQuery, IReadOnlyList<PaysRechercheDto>>
{
    /// <inheritdoc />
    public Task<IReadOnlyList<PaysRechercheDto>> Handle(
        ListerPaysRechercheQuery request,
        CancellationToken cancellationToken)
    {
        var sources = fournisseurs.ToList();
        IReadOnlyList<PaysRechercheDto> pays = PaysRecherche.Tous
            .Select(p => new PaysRechercheDto(
                p.Key,
                p.Value.Libelle,
                p.Value.Region,
                sources.Where(f => f.PrendEnCharge(p.Key)).Select(f => f.Nom).ToList()))
            .ToList();

        return Task.FromResult(pays);
    }
}
