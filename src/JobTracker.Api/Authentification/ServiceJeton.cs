using System.Security.Claims;
using System.Text;
using JobTracker.Api.Contracts;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace JobTracker.Api.Authentification;

/// <summary>
/// Émet les jetons JWT (signés en HMAC-SHA256) remis après une connexion réussie.
/// </summary>
/// <param name="options">Options des jetons (émetteur, audience, clé, durée).</param>
/// <param name="timeProvider">Horloge (remplaçable en test).</param>
public sealed class ServiceJeton(IOptions<OptionsJwt> options, TimeProvider timeProvider)
{
    /// <summary>Nom de la revendication portant le nom d'utilisateur.</summary>
    public const string RevendicationNom = "name";

    /// <summary>
    /// Crée un jeton pour l'utilisateur donné.
    /// </summary>
    /// <param name="nomUtilisateur">Nom de l'utilisateur authentifié.</param>
    /// <returns>Le jeton et sa date d'expiration (UTC).</returns>
    /// <exception cref="InvalidOperationException">Si la clé de signature n'est pas configurée.</exception>
    public ReponseConnexion CreerJeton(string nomUtilisateur)
    {
        var jwt = options.Value;
        if (!jwt.CleEstValide)
        {
            throw new InvalidOperationException(
                $"La clé « {OptionsJwt.Section}:Cle » est absente ou trop courte ; impossible de signer le jeton.");
        }

        var maintenant = timeProvider.GetUtcNow().UtcDateTime;
        var expiration = maintenant.AddMinutes(jwt.DureeMinutes);
        var cle = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Cle!));

        var descripteur = new SecurityTokenDescriptor
        {
            Issuer = jwt.Emetteur,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub", nomUtilisateur),
                new Claim(RevendicationNom, nomUtilisateur),
                new Claim("jti", Guid.NewGuid().ToString("N")),
            }),
            IssuedAt = maintenant,
            NotBefore = maintenant,
            Expires = expiration,
            SigningCredentials = new SigningCredentials(cle, SecurityAlgorithms.HmacSha256),
        };

        var jeton = new JsonWebTokenHandler().CreateToken(descripteur);
        return new ReponseConnexion(jeton, expiration);
    }
}
