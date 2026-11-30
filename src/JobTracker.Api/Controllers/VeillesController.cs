using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Veilles.CreerVeille;
using JobTracker.Application.Features.Veilles.ListerPays;
using JobTracker.Application.Features.Veilles.ListerVeilles;
using JobTracker.Application.Features.Veilles.ModifierVeille;
using JobTracker.Application.Features.Veilles.SupprimerVeille;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Veilles personnalisées : recherches par mots-clés, pays et villes exécutées par la collecte des offres
/// suggérées.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/veilles")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class VeillesController(ISender sender) : ControllerBase
{
    /// <summary>Retourne toutes les veilles, triées par nom.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des veilles (éventuellement vide).</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<VeilleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VeilleDto>>> Lister(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerVeillesQuery(), cancellationToken));

    /// <summary>Retourne les pays proposés, avec les sources configurées qui les couvrent.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des pays.</response>
    [HttpGet("pays")]
    [ProducesResponseType(typeof(IReadOnlyList<PaysRechercheDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PaysRechercheDto>>> ListerPays(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerPaysRechercheQuery(), cancellationToken));

    /// <summary>Crée une veille.</summary>
    /// <param name="commande">Nom, mots-clés, pays, villes et état.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Veille créée.</response>
    /// <response code="400">Données invalides.</response>
    [HttpPost]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IdentifiantRessource>> Creer(CreerVeilleCommand commande, CancellationToken cancellationToken)
    {
        var id = await sender.Send(commande, cancellationToken);
        return Created($"/api/veilles/{id}", new IdentifiantRessource(id));
    }

    /// <summary>Remplace tous les champs d'une veille.</summary>
    /// <param name="id">Identifiant de la veille.</param>
    /// <param name="requete">Nouveaux champs.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Veille modifiée.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Veille introuvable.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Modifier(Guid id, VeilleRequete requete, CancellationToken cancellationToken)
    {
        await sender.Send(
            new ModifierVeilleCommand(id, requete.Nom, requete.MotsCles, requete.Pays, requete.Lieux, requete.Active),
            cancellationToken);
        return NoContent();
    }

    /// <summary>Supprime une veille (les offres déjà trouvées sont conservées).</summary>
    /// <param name="id">Identifiant de la veille.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Veille supprimée.</response>
    /// <response code="404">Veille introuvable.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerVeilleCommand(id), cancellationToken);
        return NoContent();
    }
}
