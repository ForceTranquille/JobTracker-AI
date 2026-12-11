using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Postes.RechercherPostes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>Recherche de postes dans toutes les provinces du Canada, par code CNP et mots-clés.</summary>
/// <param name="sender">Médiateur qui transmet les requêtes à la couche Application.</param>
[ApiController]
[Route("api/postes")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class PostesController(ISender sender) : ControllerBase
{
    /// <summary>Cherche des postes ; rien n'est enregistré.</summary>
    /// <param name="province">Code de la province (ex. « ON ») ; absent pour toutes.</param>
    /// <param name="codeCnp">Code CNP du métier ; obligatoire sans mots-clés.</param>
    /// <param name="motsCles">Mots-clés libres ; obligatoires sans code CNP.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Postes trouvés et sources en échec.</response>
    /// <response code="400">Critère invalide, ou ni métier ni mots-clés.</response>
    [HttpGet]
    [ProducesResponseType(typeof(RecherchePostesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RecherchePostesDto>> Rechercher(
        [FromQuery] string? province,
        [FromQuery] string? codeCnp,
        [FromQuery] string? motsCles,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new RechercherPostesQuery(province, codeCnp, motsCles), cancellationToken));
}
