using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Candidatures.AnnulerRelance;
using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Application.Features.Candidatures.ChangerStatutCandidature;
using JobTracker.Application.Features.Candidatures.CreerCandidature;
using JobTracker.Application.Features.Candidatures.GenererCvAdapte;
using JobTracker.Application.Features.Candidatures.GenererLettreMotivation;
using JobTracker.Application.Features.Candidatures.ListerCandidatures;
using JobTracker.Application.Features.Candidatures.ListerRelancesDues;
using JobTracker.Application.Features.Candidatures.ModifierNotesCandidature;
using JobTracker.Application.Features.Candidatures.ObtenirCandidature;
using JobTracker.Application.Features.Candidatures.PlanifierRelance;
using JobTracker.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Candidatures : création, suivi du statut, relances, notes, score de correspondance, lettre de motivation et
/// CV adapté à l'offre.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/candidatures")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class CandidaturesController(ISender sender) : ControllerBase
{
    /// <summary>Crée une candidature (au statut <c>Brouillon</c>) pour une offre existante.</summary>
    /// <param name="commande">Offre visée et notes facultatives.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Candidature créée ; l'en-tête Location pointe vers elle.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Offre d'emploi introuvable.</response>
    [HttpPost]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdentifiantRessource>> Creer(
        CreerCandidatureCommand commande,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(commande, cancellationToken);
        return CreatedAtAction(nameof(Obtenir), new { id }, new IdentifiantRessource(id));
    }

    /// <summary>Retourne une candidature par son identifiant, historique inclus.</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Candidature trouvée.</response>
    /// <response code="404">Candidature introuvable.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CandidatureDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidatureDto>> Obtenir(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new ObtenirCandidatureQuery(id), cancellationToken));

    /// <summary>Retourne les candidatures, éventuellement filtrées par statut.</summary>
    /// <param name="statut">Filtre facultatif (ex. <c>Postulee</c>).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des candidatures (éventuellement vide).</response>
    /// <response code="400">Statut invalide.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CandidatureDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<CandidatureDto>>> Lister(
        [FromQuery] StatutCandidature? statut,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerCandidaturesQuery(statut), cancellationToken));

    /// <summary>Retourne les candidatures dont la relance est arrivée à échéance aujourd'hui.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des relances dues (éventuellement vide).</response>
    [HttpGet("relances-dues")]
    [ProducesResponseType(typeof(IReadOnlyList<CandidatureDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CandidatureDto>>> ListerRelancesDues(
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerRelancesDuesQuery(), cancellationToken));

    /// <summary>Fait évoluer le statut d'une candidature (transitions contrôlées par le domaine).</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="requete">Statut visé et commentaire facultatif.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Statut modifié.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Candidature introuvable.</response>
    /// <response code="422">Transition de statut interdite.</response>
    [HttpPut("{id:guid}/statut")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangerStatut(
        Guid id,
        ChangerStatutRequete requete,
        CancellationToken cancellationToken)
    {
        if (requete.NouveauStatut is not { } nouveauStatut)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Le nouveau statut est obligatoire.");
        }

        await sender.Send(
            new ChangerStatutCandidatureCommand(id, nouveauStatut, requete.Commentaire),
            cancellationToken);
        return NoContent();
    }

    /// <summary>Planifie (ou remplace) la relance d'une candidature.</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="requete">Date de relance.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Relance planifiée.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Candidature introuvable.</response>
    /// <response code="422">Date passée ou candidature terminée.</response>
    [HttpPut("{id:guid}/relance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PlanifierRelance(
        Guid id,
        PlanifierRelanceRequete requete,
        CancellationToken cancellationToken)
    {
        if (requete.Date is not { } date)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "La date de relance est obligatoire.");
        }

        await sender.Send(new PlanifierRelanceCommand(id, date), cancellationToken);
        return NoContent();
    }

    /// <summary>Annule la relance planifiée d'une candidature (sans effet s'il n'y en a pas).</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Relance annulée.</response>
    /// <response code="404">Candidature introuvable.</response>
    [HttpDelete("{id:guid}/relance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AnnulerRelance(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new AnnulerRelanceCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Remplace les notes personnelles d'une candidature ; une valeur vide les efface.</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="requete">Nouvelles notes.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Notes modifiées.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Candidature introuvable.</response>
    [HttpPut("{id:guid}/notes")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ModifierNotes(
        Guid id,
        ModifierNotesRequete requete,
        CancellationToken cancellationToken)
    {
        await sender.Send(new ModifierNotesCandidatureCommand(id, requete.Notes), cancellationToken);
        return NoContent();
    }

    /// <summary>Calcule (ou recalcule) le score de correspondance profil / offre et l'enregistre.</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Score calculé.</response>
    /// <response code="400">Aucun profil n'a encore été créé.</response>
    /// <response code="404">Candidature ou offre introuvable.</response>
    [HttpPost("{id:guid}/score")]
    [ProducesResponseType(typeof(ScoreCorrespondanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ScoreCorrespondanceDto>> CalculerScore(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new CalculerScoreCandidatureCommand(id), cancellationToken));

    /// <summary>Rédige avec l'IA une lettre de motivation pour la candidature et l'enregistre.</summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="requete">Corps facultatif : ton souhaité (ex. <c>{ "ton": "chaleureux" }</c>).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Lettre générée.</response>
    /// <response code="400">Données invalides ou aucun profil.</response>
    /// <response code="404">Candidature, offre ou entreprise introuvable.</response>
    /// <response code="503">Service d'IA indisponible ou mal configuré.</response>
    [HttpPost("{id:guid}/lettre-motivation")]
    [ProducesResponseType(typeof(LettreMotivationReponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<LettreMotivationReponse>> GenererLettreMotivation(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] GenererLettreMotivationRequete? requete,
        CancellationToken cancellationToken)
    {
        var lettre = await sender.Send(new GenererLettreMotivationCommand(id, requete?.Ton), cancellationToken);
        return Ok(new LettreMotivationReponse(lettre));
    }

    /// <summary>
    /// Rédige avec l'IA un CV adapté à l'offre de la candidature et l'enregistre. Le texte est structuré
    /// (« # » nom, « ## » sections, « - » puces) pour l'export en Word ou en PDF.
    /// </summary>
    /// <param name="id">Identifiant de la candidature.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">CV généré.</response>
    /// <response code="400">Aucun profil.</response>
    /// <response code="404">Candidature, offre ou entreprise introuvable.</response>
    /// <response code="503">Service d'IA indisponible ou mal configuré.</response>
    [HttpPost("{id:guid}/cv-adapte")]
    [ProducesResponseType(typeof(CvAdapteReponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CvAdapteReponse>> GenererCvAdapte(Guid id, CancellationToken cancellationToken)
        => Ok(new CvAdapteReponse(await sender.Send(new GenererCvAdapteCommand(id), cancellationToken)));
}
