using MediatR;

namespace JobTracker.Application.Features.Veilles.SupprimerVeille;

/// <summary>Commande qui supprime une veille (les offres déjà trouvées sont conservées).</summary>
public sealed record SupprimerVeilleCommand(Guid Id) : IRequest;
