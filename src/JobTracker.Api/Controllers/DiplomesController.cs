using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Diplomes.AjouterPieceDiplome;
using JobTracker.Application.Features.Diplomes.EnregistrerDiplome;
using JobTracker.Application.Features.Diplomes.LireDocumentDiplome;
using JobTracker.Application.Features.Diplomes.ListerDiplomes;
using JobTracker.Application.Features.Diplomes.ObtenirFichierPieceDiplome;
using JobTracker.Application.Features.Diplomes.SupprimerDiplome;
using JobTracker.Application.Features.Diplomes.SupprimerPieceDiplome;
using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Diplômes du profil : fiches, pièces jointes (copie du diplôme, équivalence, relevé de notes) et lecture d'un
/// document par l'IA pour préremplir une fiche.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/profil/diplomes")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class DiplomesController(ISender sender) : ControllerBase
{
    /// <summary>Taille maximale d'une requête de téléversement : le fichier plus l'enveloppe multipart.</summary>
    private const long TailleMaxRequete = FichierJustificatif.TailleMaxOctets + (64 * 1024);

    /// <summary>Retourne les diplômes, leurs pièces (sans contenu) et le plus haut niveau reconnu.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Les diplômes, du plus récent au plus ancien.</response>
    [HttpGet]
    [ProducesResponseType(typeof(DossierDiplomesDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DossierDiplomesDto>> Lister(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new ListerDiplomesQuery(), cancellationToken));

    /// <summary>Crée un diplôme.</summary>
    /// <param name="requete">Fiche du diplôme.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Diplôme créé.</response>
    /// <response code="400">Champ manquant ou invalide.</response>
    [HttpPost]
    [ProducesResponseType(typeof(DiplomeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiplomeDto>> Creer(DiplomeRequete requete, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requete);
        var diplome = await sender.Send(Commande(null, requete), cancellationToken);
        return Created($"api/profil/diplomes/{diplome.Id}", diplome);
    }

    /// <summary>Modifie un diplôme.</summary>
    /// <param name="id">Diplôme à modifier.</param>
    /// <param name="requete">Nouvelle fiche.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Diplôme modifié.</response>
    /// <response code="400">Champ manquant ou invalide.</response>
    /// <response code="404">Diplôme introuvable.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(DiplomeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DiplomeDto>> Modifier(
        Guid id,
        DiplomeRequete requete,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requete);
        return Ok(await sender.Send(Commande(id, requete), cancellationToken));
    }

    /// <summary>Supprime un diplôme et toutes ses pièces.</summary>
    /// <param name="id">Diplôme à supprimer.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Diplôme supprimé.</response>
    /// <response code="404">Diplôme introuvable.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Supprimer(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerDiplomeCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Fait lire un document (formulaire multipart, champ <c>fichier</c>) par l'IA pour préremplir une fiche.
    /// Rien n'est enregistré.
    /// </summary>
    /// <param name="fichier">PDF ou photo (JPEG, PNG, WebP) de 10 Mo au plus.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Ce que l'IA a pu lire ; les champs illisibles valent null.</response>
    /// <response code="400">Fichier absent, vide ou trop gros.</response>
    /// <response code="422">Le format n'est pas pris en charge.</response>
    /// <response code="503">Service d'IA indisponible : la fiche se remplit alors à la main.</response>
    [HttpPost("lecture")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleMaxRequete)]
    [ProducesResponseType(typeof(LectureDiplomeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<LectureDiplomeDto>> Lire(IFormFile? fichier, CancellationToken cancellationToken)
    {
        if (VerifierFichier(fichier) is { } probleme)
        {
            return probleme;
        }

        var contenu = await LireAsync(fichier!, cancellationToken);
        return Ok(await sender.Send(new LireDocumentDiplomeCommand(fichier!.FileName, contenu), cancellationToken));
    }

    /// <summary>Joint un fichier au diplôme (formulaire multipart, champs <c>fichier</c> et <c>type</c>).</summary>
    /// <param name="id">Diplôme concerné.</param>
    /// <param name="fichier">PDF ou photo (JPEG, PNG, WebP) de 10 Mo au plus.</param>
    /// <param name="type">Nature de la pièce : Diplome, Equivalence, ReleveNotes ou Autre.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="201">Pièce ajoutée.</response>
    /// <response code="400">Fichier absent, vide, trop gros, ou type manquant.</response>
    /// <response code="404">Diplôme introuvable.</response>
    /// <response code="422">Format non pris en charge, ou trop de pièces pour ce diplôme.</response>
    [HttpPost("{id:guid}/pieces")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleMaxRequete)]
    [ProducesResponseType(typeof(PieceDiplomeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PieceDiplomeDto>> AjouterPiece(
        Guid id,
        IFormFile? fichier,
        [FromForm] TypePieceDiplome? type,
        CancellationToken cancellationToken)
    {
        if (VerifierFichier(fichier) is { } probleme)
        {
            return probleme;
        }

        if (type is null)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["type"] = ["Choisissez le type de document : diplôme, équivalence, relevé de notes ou autre."],
            }));
        }

        var contenu = await LireAsync(fichier!, cancellationToken);
        var piece = await sender.Send(
            new AjouterPieceDiplomeCommand(id, type.Value, fichier!.FileName, contenu),
            cancellationToken);
        return Created($"api/profil/diplomes/{id}/pieces/{piece.Id}/fichier", piece);
    }

    /// <summary>Télécharge le fichier d'une pièce.</summary>
    /// <param name="id">Diplôme concerné.</param>
    /// <param name="pieceId">Pièce demandée.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Le fichier, avec son type réel.</response>
    /// <response code="404">Pièce introuvable pour ce diplôme.</response>
    [HttpGet("{id:guid}/pieces/{pieceId:guid}/fichier")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TelechargerPiece(Guid id, Guid pieceId, CancellationToken cancellationToken)
    {
        var fichier = await sender.Send(new ObtenirFichierPieceDiplomeQuery(id, pieceId), cancellationToken);
        if (fichier is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ressource introuvable.",
                detail: "Cette pièce n'existe pas pour ce diplôme.");
        }

        return File(fichier.Contenu, fichier.TypeContenu, fichier.NomFichier);
    }

    /// <summary>Retire une pièce du diplôme.</summary>
    /// <param name="id">Diplôme concerné.</param>
    /// <param name="pieceId">Pièce à retirer.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Pièce retirée.</response>
    /// <response code="404">Pièce introuvable pour ce diplôme.</response>
    [HttpDelete("{id:guid}/pieces/{pieceId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SupprimerPiece(Guid id, Guid pieceId, CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerPieceDiplomeCommand(id, pieceId), cancellationToken);
        return NoContent();
    }

    private static EnregistrerDiplomeCommand Commande(Guid? id, DiplomeRequete requete) =>
        new(
            id,
            requete.Titre,
            requete.Etablissement,
            requete.Pays,
            requete.AnneeObtention,
            requete.Niveau,
            requete.Domaine,
            requete.NiveauEquivalence);

    /// <summary>Refuse un fichier absent, vide ou trop gros avant de le lire en mémoire.</summary>
    private ActionResult? VerifierFichier(IFormFile? fichier)
    {
        if (fichier is null || fichier.Length == 0)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Choisissez un PDF ou une photo du document."],
            }));
        }

        if (fichier.Length > FichierJustificatif.TailleMaxOctets)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["fichier"] = [$"Le fichier ne doit pas dépasser {FichierJustificatif.TailleMaxOctets / (1024 * 1024)} Mo."],
            }));
        }

        return null;
    }

    private static async Task<byte[]> LireAsync(IFormFile fichier, CancellationToken cancellationToken)
    {
        using var memoire = new MemoryStream((int)fichier.Length);
        await fichier.CopyToAsync(memoire, cancellationToken);
        return memoire.ToArray();
    }
}
