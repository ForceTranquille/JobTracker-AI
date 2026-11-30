using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Veilles.ListerPays;

/// <summary>Requête qui retourne les pays proposés dans les veilles, avec les sources qui les couvrent.</summary>
public sealed record ListerPaysRechercheQuery : IRequest<IReadOnlyList<PaysRechercheDto>>;
