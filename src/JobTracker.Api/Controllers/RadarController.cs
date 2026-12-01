using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Radar.AjouterFavori;
using JobTracker.Application.Features.Radar.ListerCodesCnp;
using JobTracker.Application.Features.Radar.ListerFavoris;
using JobTracker.Application.Features.Radar.ModifierFavori;
using JobTracker.Application.Features.Radar.RechercherEntreprises;
using JobTracker.Application.Features.Radar.SupprimerFavori;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Radar d'embauche : les entreprises qui recrutent dans une région (par secteur ou code CNP), et les entreprises
/// gardées sous le radar avec le statut de la démarche, le contact et les notes.
/// </summary>
/// <param name="sender">Médiateur qui transmet les commandes et requêtes à la couche Application.</param>
[ApiController]
[Route("api/radar")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class RadarController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Cherche les entreprises qui recrutent et enregistre le nombre d'offres des favoris retrouvés (tendance).
    /// </summary>
    /// <param name="requete">Lieu, pays, secteur et code CNP (tous facultatifs).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Entreprises trouvées, intitulés cherchés et recherches en échec.</response>
    /// <response code="400">Critère invalide (pays ou code CNP inconnu, texte trop long).</response>
    [HttpPost("recherche")]
    [ProducesResponseType(typeof(RechercheRadarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RechercheRadarDto>> Rechercher(
        RechercheRadarRequete requete,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(
            new RechercherEntreprisesRadarCommand(requete.Lieu, requete.Pays, requete.Secteur, requete.CodeCnp),
            cancellationToken));

    /// <summary>Codes CNP des métiers des TI proposés dans la recherche.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste des codes et de leurs titres.</response>
    [HttpGet("cnp")]
    [ProducesResponseType(typeof(IReadOnlyList<CodeCnpDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CodeCnpDto>>> CodesCnp(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerCodesCnpQuery(), cancellationToken));

    /// <summary>Entreprises gardées sous le radar, triées par nom.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Liste (éventuellement vide).</response>
    [HttpGet("favoris")]
    [ProducesResponseType(typeof(IReadOnlyList<EntrepriseRadarDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntrepriseRadarDto>>> Favoris(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ListerFavorisRadarQuery(), cancellationToken));

    /// <summary>Garde une entreprise sous le radar ; si elle y est déjà (même nom), retourne son identifiant.</summary>
    /// <param name="requete">Nom, ville, secteur, nombre d'offres actives et clé des critères de la recherche.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Favori créé ou existant.</response>
    /// <response code="400">Données invalides.</response>
    [HttpPost("favoris")]
    [ProducesResponseType(typeof(IdentifiantRessource), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IdentifiantRessource>> AjouterFavori(
        AjouterFavoriRadarRequete requete,
        CancellationToken cancellationToken)
        => Ok(new IdentifiantRessource(await sender.Send(
            new AjouterFavoriRadarCommand(requete.Nom, requete.Ville, requete.Secteur, requete.OffresActives, requete.Criteres),
            cancellationToken)));

    /// <summary>Met à jour la fiche d'un favori : statut, page carrières, contact et notes.</summary>
    /// <param name="id">Identifiant du favori.</param>
    /// <param name="requete">Nouvelles valeurs (un champ facultatif vide est effacé).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Fiche mise à jour.</response>
    /// <response code="400">Données invalides.</response>
    /// <response code="404">Favori introuvable.</response>
    [HttpPut("favoris/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ModifierFavori(
        Guid id,
        ModifierFavoriRadarRequete requete,
        CancellationToken cancellationToken)
    {
        await sender.Send(
            new ModifierFavoriRadarCommand(
                id, requete.Statut, requete.Ville, requete.Secteur, requete.SiteCarrieres, requete.ContactNom,
                requete.ContactPoste, requete.ContactCourriel, requete.ContactLinkedIn, requete.Notes),
            cancellationToken);
        return NoContent();
    }

    /// <summary>Retire une entreprise du radar.</summary>
    /// <param name="id">Identifiant du favori.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Favori retiré.</response>
    /// <response code="404">Favori introuvable.</response>
    [HttpDelete("favoris/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SupprimerFavori(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerFavoriRadarCommand(id), cancellationToken);
        return NoContent();
    }
}
