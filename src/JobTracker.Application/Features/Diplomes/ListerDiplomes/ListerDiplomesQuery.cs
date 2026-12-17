using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.ListerDiplomes;

/// <summary>Requête qui retourne les diplômes du profil, leurs pièces et le plus haut niveau reconnu.</summary>
public sealed record ListerDiplomesQuery : IRequest<DossierDiplomesDto>;
