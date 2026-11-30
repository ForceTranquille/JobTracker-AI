using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Alertes.TesterAlertes;

/// <summary>
/// Envoie une alerte d'essai (une offre fictive) sur chaque canal configuré, pour vérifier la configuration du
/// courriel et de ntfy sans attendre la prochaine collecte.
/// </summary>
public sealed record TesterAlertesCommand : IRequest<TestAlertesDto>;
