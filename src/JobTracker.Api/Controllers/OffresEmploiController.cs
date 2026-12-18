using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.OffresEmploi.AnalyserOffreEmploi;
using JobTracker.Application.Features.OffresEmploi.CreerOffreEmploi;
using JobTracker.Application.Features.OffresEmploi.ListerOffresEmploi;
using JobTracker.Application.Features.OffresEmploi.ModifierOffreEmploi;
using JobTracker.Application.Features.OffresEmploi.ObtenirOffreEmploi;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Offres d'emploi (compétences demandées incluses).
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/offres-emploi")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class OffresEmploiController(ISender sender) : ControllerBase
{
    /// <summary>Crée une offre d'emploi pour une entreprise existante.</summary>
    /// <param name="commande">Données de l'offre, compétences incluses.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Offre créée ; l'en-tête Location pointe vers elle.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Entreprise introuvable.</response>
    /// <response code="422">Règle métier non respectée.</response>
    [HttpPost]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IdentifiantRessource>> Creer(
        CreerOffreEmploiCommand commande,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(commande, cancellationToken);
        return CreatedAtAction(nameof(Obtenir), new { id }, new IdentifiantRessource(id));
    }

    /// <summary>Retourne une offre d'emploi par son identifiant.</summary>
    /// <param name="id">Identifiant de l'offre.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Offre trouvée.</response>
    /// <response code="404">Offre introuvable.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OffreEmploiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OffreEmploiDto>> Obtenir(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new ObtenirOffreEmploiQuery(id), cancellationToken));

    /// <summary>Modifie une offre d'emploi.</summary>
    /// <param name="id">Offre à modifier.</param>
    /// <param name="requete">Nouvelles informations ; sans compétences, celles de l'offre sont gardées.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Offre modifiée, telle qu'enregistrée.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Offre ou entreprise introuvable.</response>
    /// <response code="422">Règle métier non respectée.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(OffreEmploiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OffreEmploiDto>> Modifier(
        Guid id,
        ModifierOffreEmploiRequete requete,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requete);
        var commande = new ModifierOffreEmploiCommand(
            id,
            requete.Titre,
            requete.Description,
            requete.EntrepriseId,
            requete.TypeEmploi,
            requete.ModeTravail,
            requete.Url,
            requete.Localisation,
            requete.Salaire,
            requete.DatePublication,
            requete.Competences);
        return Ok(await sender.Send(commande, cancellationToken));
    }

    /// <summary>
    /// Analyse la description de l'offre avec l'IA et ajoute les compétences détectées qui n'y figurent pas encore.
    /// </summary>
    /// <param name="id">Identifiant de l'offre.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Offre mise à jour, compétences incluses.</response>
    /// <response code="404">Offre introuvable.</response>
    /// <response code="503">Service d'IA indisponible ou mal configuré.</response>
    [HttpPost("{id:guid}/analyse")]
    [ProducesResponseType(typeof(OffreEmploiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<OffreEmploiDto>> Analyser(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new AnalyserOffreEmploiCommand(id), cancellationToken));

    /// <summary>Retourne les offres d'emploi, éventuellement filtrées par entreprise.</summary>
    /// <param name="entrepriseId">Filtre facultatif sur l'entreprise.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des offres (éventuellement vide).</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OffreEmploiDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OffreEmploiDto>>> Lister(
        [FromQuery] Guid? entrepriseId,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerOffresEmploiQuery(entrepriseId), cancellationToken));
}
