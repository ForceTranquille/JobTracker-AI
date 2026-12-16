using JobTracker.Application.Dtos;
using JobTracker.Application.Features.OffresSuggerees.AjouterOffreSuggeree;
using JobTracker.Application.Features.OffresSuggerees.CapturerOffre;
using JobTracker.Application.Features.OffresSuggerees.CollecterOffres;
using JobTracker.Application.Features.OffresSuggerees.IgnorerOffreSuggeree;
using JobTracker.Application.Features.OffresSuggerees.ListerOffresSuggerees;
using JobTracker.Application.Features.OffresSuggerees.ObtenirResumeOffresSuggerees;
using JobTracker.Application.Features.OffresSuggerees.RestaurerOffreSuggeree;
using JobTracker.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Offres suggérées : offres collectées chaque jour auprès d'une source externe (Adzuna, ou offres d'exemple),
/// notées par rapport au profil, puis ignorées, restaurées ou ajoutées aux candidatures.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/offres-suggerees")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class OffresSuggereesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retourne les offres suggérées, de la meilleure correspondance à la moins bonne (puis des plus récentes
    /// aux plus anciennes).
    /// </summary>
    /// <param name="statut">Statut voulu : <c>Nouvelle</c> (par défaut), <c>Ignoree</c> ou <c>Ajoutee</c>.</param>
    /// <param name="scoreMin">Score minimal facultatif (0 à 100) ; les offres sans score sont alors exclues.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des offres (éventuellement vide).</response>
    /// <response code="400">Statut ou score invalide.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OffreSuggereeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<OffreSuggereeDto>>> Lister(
        [FromQuery] StatutSuggestion? statut,
        [FromQuery] int? scoreMin,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(
            new ListerOffresSuggereesQuery(statut ?? StatutSuggestion.Nouvelle, scoreMin),
            cancellationToken));

    /// <summary>
    /// Retourne le résumé des offres suggérées : source configurée, nombre de nouvelles offres, meilleur score.
    /// </summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Résumé.</response>
    [HttpGet("resume")]
    [ProducesResponseType(typeof(ResumeOffresSuggereesDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResumeOffresSuggereesDto>> ObtenirResume(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ObtenirResumeOffresSuggereesQuery(), cancellationToken));

    /// <summary>
    /// Lance une collecte immédiate (mêmes critères que la collecte quotidienne) et retourne son bilan.
    /// </summary>
    /// <remarks>
    /// Une recherche en échec n'interrompt pas la collecte : son message figure dans <c>erreurs</c>.
    /// </remarks>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Bilan de la collecte.</response>
    [HttpPost("actualiser")]
    [ProducesResponseType(typeof(CollecteResultatDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CollecteResultatDto>> Actualiser(CancellationToken cancellationToken)
        => Ok(await sender.Send(new CollecterOffresCommand(), cancellationToken));

    /// <summary>
    /// Enregistre une offre capturée par l'extension de navigateur (source « Extension »), avec ses compétences
    /// et son score.
    /// </summary>
    /// <remarks>
    /// Une même annonce (même adresse une fois les paramètres de suivi retirés) n'est enregistrée qu'une fois :
    /// une seconde capture renvoie l'offre existante avec <c>dejaCapturee = true</c>.
    /// </remarks>
    /// <param name="commande">Offre lue sur la page (titre et adresse obligatoires).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Offre enregistrée.</response>
    /// <response code="200">Offre déjà capturée : elle est renvoyée telle quelle.</response>
    /// <response code="400">Données invalides.</response>
    [HttpPost("capturer")]
    [ProducesResponseType(typeof(CaptureOffreResultatDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CaptureOffreResultatDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CaptureOffreResultatDto>> Capturer(
        CapturerOffreCommand commande,
        CancellationToken cancellationToken)
    {
        var resultat = await sender.Send(commande, cancellationToken);
        return resultat.DejaCapturee ? Ok(resultat) : StatusCode(StatusCodes.Status201Created, resultat);
    }

    /// <summary>Écarte une offre suggérée (sans effet si elle est déjà ignorée).</summary>
    /// <param name="id">Identifiant de l'offre suggérée.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Offre ignorée.</response>
    /// <response code="404">Offre suggérée introuvable.</response>
    /// <response code="422">L'offre a déjà été ajoutée aux candidatures.</response>
    [HttpPost("{id:guid}/ignorer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Ignorer(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new IgnorerOffreSuggereeCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Remet une offre ignorée parmi les nouvelles (sans effet si elle est déjà nouvelle).</summary>
    /// <param name="id">Identifiant de l'offre suggérée.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Offre restaurée.</response>
    /// <response code="404">Offre suggérée introuvable.</response>
    /// <response code="422">L'offre a déjà été ajoutée aux candidatures.</response>
    [HttpPost("{id:guid}/restaurer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Restaurer(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RestaurerOffreSuggereeCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Ajoute une offre suggérée aux candidatures : entreprise (trouvée ou créée), offre d'emploi et candidature
    /// au statut <c>Brouillon</c>, avec le score.
    /// </summary>
    /// <param name="id">Identifiant de l'offre suggérée.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Candidature créée ; l'en-tête Location pointe vers elle.</response>
    /// <response code="404">Offre suggérée introuvable.</response>
    /// <response code="422">L'offre a déjà été ajoutée aux candidatures.</response>
    [HttpPost("{id:guid}/ajouter")]
    [ProducesResponseType(typeof(OffreSuggereeAjouteeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OffreSuggereeAjouteeDto>> Ajouter(Guid id, CancellationToken cancellationToken)
    {
        var resultat = await sender.Send(new AjouterOffreSuggereeCommand(id), cancellationToken);
        return CreatedAtAction(
            nameof(CandidaturesController.Obtenir),
            "Candidatures",
            new { id = resultat.CandidatureId },
            resultat);
    }
}
