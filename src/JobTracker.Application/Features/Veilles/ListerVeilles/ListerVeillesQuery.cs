using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Veilles.ListerVeilles;

/// <summary>Requête qui retourne toutes les veilles personnalisées, triées par nom.</summary>
public sealed record ListerVeillesQuery : IRequest<IReadOnlyList<VeilleDto>>;
