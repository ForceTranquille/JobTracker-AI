using MediatR;

namespace JobTracker.Application.Features.Candidatures.PlanifierRelance;

/// <summary>
/// Commande qui planifie une relance auprès de l'employeur pour une candidature.
/// </summary>
/// <param name="CandidatureId">Candidature concernée.</param>
/// <param name="Date">Date de relance ; doit être postérieure à la date du jour (règle du domaine).</param>
public sealed record PlanifierRelanceCommand(Guid CandidatureId, DateOnly Date) : IRequest;
