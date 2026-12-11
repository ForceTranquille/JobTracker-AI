using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Postes.RechercherPostes;

/// <summary>Cherche des postes au Canada, par métier (code CNP), par mots-clés, ou les deux.</summary>
/// <param name="Province">Code de la province (ex. « ON ») ; vide pour toutes.</param>
/// <param name="CodeCnp">Code CNP du métier (ex. « 21232 »).</param>
/// <param name="MotsCles">Mots-clés libres (ex. « Angular », « gestion documentaire »).</param>
public sealed record RechercherPostesQuery(string? Province, string? CodeCnp, string? MotsCles) : IRequest<RecherchePostesDto>;
