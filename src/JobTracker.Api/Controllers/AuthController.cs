using System.Security.Cryptography;
using System.Text;
using JobTracker.Api.Authentification;
using JobTracker.Api.Contracts;
using JobTracker.Api.Securite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace JobTracker.Api.Controllers;

/// <summary>
/// Authentification du compte unique de l'application.
/// </summary>
/// <param name="serviceJeton">Service d'émission des jetons JWT.</param>
/// <param name="compte">Compte unique configuré (nom d'utilisateur et hachage du mot de passe).</param>
/// <param name="logger">Journal.</param>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    ServiceJeton serviceJeton,
    IOptions<OptionsCompteUnique> compte,
    ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Ouvre une session et retourne un jeton JWT.</summary>
    /// <remarks>
    /// Le jeton s'envoie ensuite dans l'en-tête <c>Authorization: Bearer &lt;jeton&gt;</c>.
    /// Le mot de passe est toujours vérifié, même si le nom d'utilisateur est faux, pour que le temps de
    /// réponse ne révèle pas si le nom existe.
    /// </remarks>
    /// <param name="requete">Nom d'utilisateur et mot de passe.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <response code="200">Connexion réussie.</response>
    /// <response code="401">Identifiants invalides.</response>
    /// <response code="429">Trop de tentatives (limite par minute, <c>Securite:Connexion:EssaisParMinute</c>).</response>
    [HttpPost("connexion")]
    [AllowAnonymous]
    [EnableRateLimiting(ExtensionsSecurite.PolitiqueConnexion)]
    [ProducesResponseType(typeof(ReponseConnexion), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public ActionResult<ReponseConnexion> Connexion(RequeteConnexion requete, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var configuration = compte.Value;
        var nomSaisi = requete.NomUtilisateur ?? string.Empty;
        var motDePasseSaisi = requete.MotDePasse ?? string.Empty;

        // La vérification du mot de passe (coûteuse, PBKDF2) est toujours faite en premier.
        var motDePasseValide = HachageMotDePasse.Verifier(configuration.MotDePasseHache, motDePasseSaisi);
        var nomValide = !string.IsNullOrEmpty(configuration.NomUtilisateur)
            && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(nomSaisi),
                Encoding.UTF8.GetBytes(configuration.NomUtilisateur));

        if (!motDePasseValide || !nomValide)
        {
            if (string.IsNullOrEmpty(configuration.NomUtilisateur))
            {
                logger.LogWarning(
                    "Tentative de connexion alors qu'aucun compte n'est configuré (section « {Section} »).",
                    OptionsCompteUnique.Section);
            }

            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Identifiants invalides.",
                detail: "Le nom d'utilisateur ou le mot de passe est incorrect.");
        }

        return Ok(serviceJeton.CreerJeton(configuration.NomUtilisateur));
    }
}
