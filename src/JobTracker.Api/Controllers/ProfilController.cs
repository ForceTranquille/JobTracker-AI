using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Profils.CreerOuMettreAJourProfil;
using JobTracker.Application.Features.Profils.ObtenirProfil;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Profil (CV et compétences) du chercheur d'emploi. L'application est mono-utilisateur :
/// il n'existe qu'un seul profil.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/profil")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class ProfilController(ISender sender) : ControllerBase
{
    /// <summary>Crée le profil s'il n'existe pas, ou le met à jour sinon.</summary>
    /// <param name="commande">Données du profil ; <c>competences</c> à <c>null</c> les laisse inchangées.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Profil créé ou mis à jour.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="422">Règle métier non respectée.</response>
    [HttpPut]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IdentifiantRessource>> CreerOuMettreAJour(
        CreerOuMettreAJourProfilCommand commande,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(commande, cancellationToken);
        return Ok(new IdentifiantRessource(id));
    }

    /// <summary>Retourne le profil.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Profil trouvé.</response>
    /// <response code="404">Aucun profil n'a encore été créé.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ProfilDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfilDto>> Obtenir(CancellationToken cancellationToken)
    {
        var profil = await sender.Send(new ObtenirProfilQuery(), cancellationToken);
        if (profil is null)
        {
            return NotFound();
        }

        return Ok(profil);
    }
}
