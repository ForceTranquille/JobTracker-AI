using MediatR;

namespace JobTracker.Application.Features.GabaritCv.SupprimerGabaritCv;

/// <summary>
/// Commande qui supprime le gabarit du CV : l'export Word reprend alors la mise en page par défaut. Sans
/// gabarit, la commande ne fait rien (suppression idempotente).
/// </summary>
public sealed record SupprimerGabaritCvCommand : IRequest;
