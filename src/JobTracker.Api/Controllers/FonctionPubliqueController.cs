using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.FonctionPublique.ChangerStatutOffrePublique;
using JobTracker.Application.Features.FonctionPublique.EnregistrerOffrePublique;
using JobTracker.Application.Features.FonctionPublique.ListerOffresPubliques;
using JobTracker.Application.Features.FonctionPublique.SupprimerOffrePublique;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Offres de la fonction publique du Québec : chaque offre est évaluée selon les diplômes du profil
/// (admissible, à vérifier, non admissible) et classée par priorité.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/fonction-publique")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class FonctionPubliqueController(ISender sender) : ControllerBase
{
    /// <summary>Retourne les offres évaluées pour aujourd'hui, les plus prioritaires d'abord.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Les offres, le niveau reconnu du profil et les corps d'emploi connus.</response>
    [HttpGet("offres")]
    [ProducesResponseType(typeof(FonctionPubliqueDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FonctionPubliqueDto>> Lister(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new ListerOffresPubliquesQuery(), cancellationToken));

    /// <summary>Ajoute une offre.</summary>
    /// <param name="requete">Fiche de l'offre.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Offre ajoutée, avec son admissibilité.</response>
    /// <response code="400">Champ manquant ou invalide.</response>
    [HttpPost("offres")]
    [ProducesResponseType(typeof(OffreFonctionPubliqueDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OffreFonctionPubliqueDto>> Creer(
        OffrePubliqueRequete requete,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requete);
        var offre = await sender.Send(Commande(null, requete), cancellationToken);
        return Created($"api/fonction-publique/offres/{offre.Id}", offre);
    }

    /// <summary>Modifie une offre.</summary>
    /// <param name="id">Offre à modifier.</param>
    /// <param name="requete">Nouvelle fiche.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Offre modifiée.</response>
    /// <response code="400">Champ manquant ou invalide.</response>
    /// <response code="404">Offre introuvable.</response>
    [HttpPut("offres/{id:guid}")]
    [ProducesResponseType(typeof(OffreFonctionPubliqueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OffreFonctionPubliqueDto>> Modifier(
        Guid id,
        OffrePubliqueRequete requete,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requete);
        return Ok(await sender.Send(Commande(id, requete), cancellationToken));
    }

    /// <summary>Note la candidature, écarte l'offre ou la remet à l'étude.</summary>
    /// <param name="id">Offre concernée.</param>
    /// <param name="requete">Nouveau statut.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Statut changé.</response>
    /// <response code="404">Offre introuvable.</response>
    [HttpPut("offres/{id:guid}/statut")]
    [ProducesResponseType(typeof(OffreFonctionPubliqueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OffreFonctionPubliqueDto>> ChangerStatut(
        Guid id,
        StatutOffrePubliqueRequete requete,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requete);
        return Ok(await sender.Send(
            new ChangerStatutOffrePubliqueCommand(id, requete.Statut, requete.DateCandidature),
            cancellationToken));
    }

    /// <summary>Supprime une offre.</summary>
    /// <param name="id">Offre à supprimer.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Offre supprimée.</response>
    /// <response code="404">Offre introuvable.</response>
    [HttpDelete("offres/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerOffrePubliqueCommand(id), cancellationToken);
        return NoContent();
    }

    private static EnregistrerOffrePubliqueCommand Commande(Guid? id, OffrePubliqueRequete r) =>
        new(id, r.Titre, r.Organisme, r.CodeCorps, r.Lieu, r.NumeroOffre, r.Url, r.DebutInscription, r.FinInscription,
            r.AnneesExperienceExigees, r.Exigences);
}
