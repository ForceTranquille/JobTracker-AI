using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Recapitulatif;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Récapitulatif du jour : relances dues, prochaines étapes du radar, candidatures préparées et meilleures offres
/// suggérées encore sans candidature. Il est aussi envoyé chaque matin après la collecte (courriel, ntfy).
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/recapitulatif")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class RecapitulatifController(ISender sender) : ControllerBase
{
    /// <summary>Retourne le récapitulatif du jour.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Récapitulatif, du plus urgent au moins urgent.</response>
    [HttpGet]
    [ProducesResponseType(typeof(RecapitulatifDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<RecapitulatifDto>> Obtenir(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ObtenirRecapitulatifQuery(), cancellationToken));

    /// <summary>Envoie le récapitulatif maintenant sur les canaux des alertes, même s'il n'y a rien à faire.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Résultat de l'envoi (les échecs figurent dans <c>erreurs</c>).</response>
    [HttpPost("envoyer")]
    [ProducesResponseType(typeof(EnvoiRecapitulatifDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EnvoiRecapitulatifDto>> Envoyer(CancellationToken cancellationToken)
        => Ok(await sender.Send(new EnvoyerRecapitulatifCommand(Force: true), cancellationToken));
}
