using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Entreprises.ListerEntreprises;

/// <summary>
/// Requête qui retourne toutes les entreprises.
/// </summary>
public sealed record ListerEntreprisesQuery : IRequest<IReadOnlyList<EntrepriseDto>>;
