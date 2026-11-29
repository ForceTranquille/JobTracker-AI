using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Entreprises.CreerEntreprise;
using JobTracker.Application.Features.Entreprises.ListerEntreprises;
using JobTracker.Application.Features.Entreprises.ObtenirEntreprise;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Entreprises auxquelles se rattachent les offres d'emploi.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/entreprises")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class EntreprisesController(ISender sender) : ControllerBase
{
    /// <summary>Crée une entreprise.</summary>
    /// <param name="commande">Données de l'entreprise.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Entreprise créée ; l'en-tête Location pointe vers elle.</response>
    /// <response code="400">Données invalides.</response>
    [HttpPost]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IdentifiantRessource>> Creer(
        CreerEntrepriseCommand commande,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(commande, cancellationToken);
        return CreatedAtAction(nameof(Obtenir), new { id }, new IdentifiantRessource(id));
    }

    /// <summary>Retourne une entreprise par son identifiant.</summary>
    /// <param name="id">Identifiant de l'entreprise.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Entreprise trouvée.</response>
    /// <response code="404">Entreprise introuvable.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EntrepriseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntrepriseDto>> Obtenir(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new ObtenirEntrepriseQuery(id), cancellationToken));

    /// <summary>Retourne toutes les entreprises.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des entreprises (éventuellement vide).</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EntrepriseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntrepriseDto>>> Lister(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerEntreprisesQuery(), cancellationToken));
}
