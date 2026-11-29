using MediatR;

namespace JobTracker.Application.Features.Candidatures.AnnulerRelance;

/// <summary>
/// Commande qui annule la relance planifiée d'une candidature (sans effet s'il n'y en a pas).
/// </summary>
public sealed record AnnulerRelanceCommand(Guid CandidatureId) : IRequest;
