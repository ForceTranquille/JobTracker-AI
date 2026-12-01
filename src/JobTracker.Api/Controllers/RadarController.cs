using System.Text;
using JobTracker.Api.Contracts;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Radar.AjouterFavori;
using JobTracker.Application.Features.Radar.Contacts;
using JobTracker.Application.Features.Radar.Contrats;
using JobTracker.Application.Features.Radar.CourrielSpontane;
using JobTracker.Application.Features.Radar.ListerCodesCnp;
using JobTracker.Application.Features.Radar.ListerFavoris;
using JobTracker.Application.Features.Radar.ModifierFavori;
using JobTracker.Application.Features.Radar.NoterDemarche;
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

    /// <summary>
    /// Note une étape dans la chronologie d'un favori (CV envoyé, entretien, note…) ; si l'étape fait avancer la
    /// démarche, le statut suit. Retourne le favori à jour (statut et chronologie).
    /// </summary>
    /// <param name="id">Identifiant du favori.</param>
    /// <param name="requete">Étape, détail et date.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Étape ajoutée ; favori à jour.</response>
    /// <response code="400">Étape inconnue, note vide ou détail trop long.</response>
    /// <response code="422">Étape datée dans le futur.</response>
    /// <response code="404">Favori introuvable.</response>
    [HttpPost("favoris/{id:guid}/demarches")]
    [ProducesResponseType(typeof(EntrepriseRadarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<EntrepriseRadarDto>> NoterDemarche(
        Guid id,
        NoterDemarcheRadarRequete requete,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new NoterDemarcheRadarCommand(id, requete.Etape, requete.Description, requete.SurvenuLeUtc), cancellationToken));

    /// <summary>Retire une étape notée par erreur (les changements de statut restent).</summary>
    /// <param name="id">Identifiant du favori.</param>
    /// <param name="evenementId">Identifiant de l'étape.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Étape retirée.</response>
    /// <response code="404">Favori ou étape introuvable.</response>
    /// <response code="422">L'étape est un changement de statut.</response>
    [HttpDelete("favoris/{id:guid}/demarches/{evenementId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RetirerDemarche(Guid id, Guid evenementId, CancellationToken cancellationToken)
    {
        await sender.Send(new RetirerDemarcheRadarCommand(id, evenementId), cancellationToken);
        return NoContent();
    }

    /// <summary>Prévoit la prochaine étape d'un favori (« Relancer Julie », le 8 décembre) ; vide pour l'effacer.</summary>
    /// <param name="id">Identifiant du favori.</param>
    /// <param name="requete">Action et date prévue.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Prochaine étape enregistrée.</response>
    /// <response code="400">Action trop longue, ou date sans action.</response>
    /// <response code="404">Favori introuvable.</response>
    [HttpPut("favoris/{id:guid}/prochaine-etape")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PrevoirProchaineEtape(Guid id, ProchaineEtapeRadarRequete requete, CancellationToken cancellationToken)
    {
        await sender.Send(new PrevoirProchaineEtapeRadarCommand(id, requete.Action, requete.Le), cancellationToken);
        return NoContent();
    }

    /// <summary>Rédige avec l'IA un courriel de candidature spontanée pour un favori.</summary>
    /// <param name="id">Identifiant du favori.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Objet, corps et destinataire (courriel du contact s'il est noté).</response>
    /// <response code="400">Aucun profil.</response>
    /// <response code="404">Favori introuvable.</response>
    /// <response code="503">Service d'IA indisponible.</response>
    [HttpPost("favoris/{id:guid}/courriel")]
    [ProducesResponseType(typeof(CourrielSpontaneDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CourrielSpontaneDto>> RedigerCourriel(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new RedigerCourrielSpontaneCommand(id), cancellationToken));

    /// <summary>Importe l'export « Connections.csv » de LinkedIn (formulaire multipart, champ <c>fichier</c>).</summary>
    /// <param name="fichier">Fichier CSV de 5 Mo au plus.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Relations importées (l'import précédent est remplacé).</response>
    /// <response code="400">Fichier absent, trop gros ou qui n'est pas l'export attendu.</response>
    [HttpPut("contacts")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxContacts + (64 * 1024))]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleMaxContacts + (64 * 1024))]
    [ProducesResponseType(typeof(ImportContactsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImportContactsDto>> ImporterContacts(IFormFile? fichier, CancellationToken cancellationToken)
    {
        if (fichier is null || fichier.Length == 0 || fichier.Length > TailleMaxContacts)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Choisissez le fichier Connections.csv de votre export LinkedIn (5 Mo au plus)."],
            }));
        }

        using var lecteur = new StreamReader(fichier.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var contenu = await lecteur.ReadToEndAsync(cancellationToken);
        return Ok(await sender.Send(new ImporterContactsLinkedInCommand(contenu), cancellationToken));
    }

    /// <summary>Nombre de relations LinkedIn importées et date de l'import.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Résumé (0 relation si rien n'a été importé).</response>
    [HttpGet("contacts")]
    [ProducesResponseType(typeof(ResumeContactsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResumeContactsDto>> ResumerContacts(CancellationToken cancellationToken)
        => Ok(await sender.Send(new ResumerContactsLinkedInQuery(), cancellationToken));

    /// <summary>Supprime toutes les relations LinkedIn importées.</summary>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="204">Relations supprimées.</response>
    [HttpDelete("contacts")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SupprimerContacts(CancellationToken cancellationToken)
    {
        await sender.Send(new SupprimerContactsLinkedInCommand(), cancellationToken);
        return NoContent();
    }

    /// <summary>Relations LinkedIn qui travaillent dans chacune des entreprises données.</summary>
    /// <param name="requete">Noms des entreprises (200 au plus).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Entreprises où au moins une relation travaille.</response>
    [HttpPost("contacts/correspondances")]
    [ProducesResponseType(typeof(IReadOnlyList<ContactsEntrepriseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ContactsEntrepriseDto>>> ContactsDansEntreprises(
        NomsEntreprisesRequete requete,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new ContactsDansEntreprisesQuery(requete.Noms ?? []), cancellationToken));

    /// <summary>Contrats publics récents (SEAO) obtenus par chacune des entreprises données.</summary>
    /// <param name="requete">Noms des entreprises (200 au plus).</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Entreprises avec au moins un contrat récent, source lue, ou erreur de la source.</response>
    [HttpPost("contrats")]
    [ProducesResponseType(typeof(SignalContratsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SignalContratsDto>> Contrats(NomsEntreprisesRequete requete, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SignalerContratsPublicsQuery(requete.Noms ?? []), cancellationToken));

    /// <summary>Taille maximale du fichier des relations LinkedIn : 5 Mo.</summary>
    private const int TailleMaxContacts = 5 * 1024 * 1024;
}
