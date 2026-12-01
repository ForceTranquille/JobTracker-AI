using JobTracker.Application.Dtos;
using JobTracker.Application.Features.GabaritCv.DefinirGabaritCv;
using JobTracker.Application.Features.GabaritCv.ObtenirFichierGabaritCv;
using JobTracker.Application.Features.GabaritCv.ObtenirGabaritCv;
using JobTracker.Application.Features.GabaritCv.SupprimerGabaritCv;
using JobTracker.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Gabarit Word (.docx) de l'utilisateur pour l'export du CV adapté. Le frontend le télécharge et en remplit
/// les balises ; sans gabarit, l'export garde la mise en page par défaut.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/profil/gabarit-cv")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class GabaritCvController(ISender sender) : ControllerBase
{
    /// <summary>Type MIME d'un document Word.</summary>
    public const string TypeDocx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <summary>Taille maximale de la requête de téléversement : le fichier plus l'enveloppe multipart.</summary>
    private const long TailleMaxRequete = GabaritCv.TailleMaxOctets + (64 * 1024);

    /// <summary>Retourne le nom, la taille et la date du gabarit.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Gabarit présent.</response>
    /// <response code="204">Aucun gabarit : l'export utilise la mise en page par défaut.</response>
    [HttpGet]
    [ProducesResponseType(typeof(GabaritCvDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<GabaritCvDto>> Obtenir(CancellationToken cancellationToken)
    {
        var gabarit = await sender.Send(new ObtenirGabaritCvQuery(), cancellationToken);
        return gabarit is null ? NoContent() : Ok(gabarit);
    }

    /// <summary>Télécharge le fichier du gabarit.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Le document .docx.</response>
    /// <response code="404">Aucun gabarit.</response>
    [HttpGet("fichier")]
    [Produces(TypeDocx)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Telecharger(CancellationToken cancellationToken)
    {
        var fichier = await sender.Send(new ObtenirFichierGabaritCvQuery(), cancellationToken);
        if (fichier is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ressource introuvable.",
                detail: "Aucun gabarit de CV n'a été téléversé.");
        }

        return File(fichier.Contenu, TypeDocx, fichier.NomFichier);
    }

    /// <summary>Téléverse le gabarit (formulaire multipart, champ <c>fichier</c>) ; remplace l'ancien.</summary>
    /// <param name="fichier">Document Word (.docx) de 5 Mo au plus, sans macro.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Gabarit enregistré.</response>
    /// <response code="400">Fichier absent, vide, trop gros ou qui n'est pas un .docx.</response>
    /// <response code="413">Requête trop volumineuse.</response>
    /// <response code="422">Le contenu n'est pas un document Word valide (ou contient des macros).</response>
    [HttpPut]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleMaxRequete)]
    [ProducesResponseType(typeof(GabaritCvDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<GabaritCvDto>> Televerser(IFormFile? fichier, CancellationToken cancellationToken)
    {
        if (fichier is null || fichier.Length == 0)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Choisissez un document Word (.docx)."],
            }));
        }

        if (fichier.Length > GabaritCv.TailleMaxOctets)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["fichier"] = [$"Le gabarit ne doit pas dépasser {GabaritCv.TailleMaxOctets / (1024 * 1024)} Mo."],
            }));
        }

        using var memoire = new MemoryStream((int)fichier.Length);
        await fichier.CopyToAsync(memoire, cancellationToken);

        var gabarit = await sender.Send(
            new DefinirGabaritCvCommand(fichier.FileName, memoire.ToArray()),
            cancellationToken);
        return Ok(gabarit);
    }

    /// <summary>Supprime le gabarit : l'export Word reprend la mise en page par défaut.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Gabarit supprimé (ou déjà absent).</response>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Supprimer(CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerGabaritCvCommand(), cancellationToken);
        return NoContent();
    }
}
