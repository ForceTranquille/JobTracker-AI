using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Competences.ListerCompetencesAApprendre;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Compétences à apprendre : les plus demandées par les offres visées et absentes du profil.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/competences-a-apprendre")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class CompetencesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retourne au plus 20 compétences manquantes, des plus demandées aux moins demandées
    /// (candidatures non terminées seulement ; liste vide sans profil).
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des compétences à apprendre (éventuellement vide).</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CompetenceAApprendreDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CompetenceAApprendreDto>>> Lister(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerCompetencesAApprendreQuery(), cancellationToken));
}
