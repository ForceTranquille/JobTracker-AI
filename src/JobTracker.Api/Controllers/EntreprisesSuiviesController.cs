using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.EntreprisesSuivies.ListerEntreprisesSuivies;
using JobTracker.Application.Features.EntreprisesSuivies.NePlusSuivreEntreprise;
using JobTracker.Application.Features.EntreprisesSuivies.SuivreEntreprise;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Entreprises suivies : leurs offres sont recherchées à chaque collecte et mises en avant parmi les offres
/// suggérées.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/entreprises-suivies")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class EntreprisesSuiviesController(ISender sender) : ControllerBase
{
    /// <summary>Retourne les entreprises suivies, triées par nom.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste (éventuellement vide).</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EntrepriseSuivieDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntrepriseSuivieDto>>> Lister(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerEntreprisesSuiviesQuery(), cancellationToken));

    /// <summary>Suit une entreprise ; si elle l'est déjà (même nom), retourne son identifiant.</summary>
    /// <param name="requete">Nom de l'entreprise.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Entreprise suivie (créée ou existante).</response>
    /// <response code="400">Nom invalide.</response>
    [HttpPost]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IdentifiantRessource>> Suivre(
        SuivreEntrepriseRequete requete,
        CancellationToken cancellationToken)
        => Ok(new IdentifiantRessource(await sender.Send(new SuivreEntrepriseCommand(requete.Nom), cancellationToken)));

    /// <summary>Retire une entreprise des entreprises suivies.</summary>
    /// <param name="id">Identifiant de l'entreprise suivie.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Entreprise retirée.</response>
    /// <response code="404">Entreprise suivie introuvable.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> NePlusSuivre(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new NePlusSuivreEntrepriseCommand(id), cancellationToken);
        return NoContent();
    }
}
