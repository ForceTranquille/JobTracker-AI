using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.IgnorerOffreSuggeree;

/// <summary>
/// Commande qui écarte une offre suggérée (sans effet si elle est déjà ignorée).
/// </summary>
/// <param name="Id">Offre suggérée concernée.</param>
public sealed record IgnorerOffreSuggereeCommand(Guid Id) : IRequest;
