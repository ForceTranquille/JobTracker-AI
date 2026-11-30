using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Alertes.TesterAlertes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Alertes des offres au score élevé (courriel, notification ntfy sur le téléphone).
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/alertes")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class AlertesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Envoie une alerte d'essai (offre fictive) sur chaque canal configuré et retourne les canaux et les échecs.
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Résultat de l'essai (les échecs figurent dans <c>erreurs</c>).</response>
    [HttpPost("essai")]
    [ProducesResponseType(typeof(TestAlertesDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TestAlertesDto>> Essayer(CancellationToken cancellationToken)
        => Ok(await sender.Send(new TesterAlertesCommand(), cancellationToken));
}
