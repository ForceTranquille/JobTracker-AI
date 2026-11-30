using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.RestaurerOffreSuggeree;

/// <summary>
/// Commande qui remet une offre suggérée ignorée parmi les nouvelles (sans effet si elle est déjà nouvelle).
/// </summary>
/// <param name="Id">Offre suggérée concernée.</param>
public sealed record RestaurerOffreSuggereeCommand(Guid Id) : IRequest;
