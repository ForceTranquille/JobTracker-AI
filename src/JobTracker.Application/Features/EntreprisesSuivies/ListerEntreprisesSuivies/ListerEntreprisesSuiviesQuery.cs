using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.EntreprisesSuivies.ListerEntreprisesSuivies;

/// <summary>Requête qui retourne les entreprises suivies, triées par nom.</summary>
public sealed record ListerEntreprisesSuiviesQuery : IRequest<IReadOnlyList<EntrepriseSuivieDto>>;
