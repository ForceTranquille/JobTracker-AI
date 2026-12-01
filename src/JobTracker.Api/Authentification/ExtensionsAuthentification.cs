using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace JobTracker.Api.Authentification;

/// <summary>
/// Enregistrement de l'authentification JWT et du compte unique.
/// </summary>
public static class ExtensionsAuthentification
{
    /// <summary>Nom de l'environnement utilisé par les tests d'intégration.</summary>
    public const string EnvironnementTests = "Testing";

    /// <summary>
    /// Enregistre les options <see cref="OptionsJwt"/> et <see cref="OptionsCompteUnique"/>,
    /// le <see cref="ServiceJeton"/> et l'authentification « Bearer ».
    /// </summary>
    /// <remarks>
    /// Les paramètres de validation sont construits à la résolution des options (et non à l'appel de
    /// cette méthode), ce qui permet aux tests de fournir leur configuration.
    /// </remarks>
    public static IServiceCollection AddAuthentificationJwt(this IServiceCollection services)
    {
        services.AddOptions<OptionsJwt>().BindConfiguration(OptionsJwt.Section);
        services.AddOptions<OptionsCompteUnique>().BindConfiguration(OptionsCompteUnique.Section);
        services.AddSingleton<ServiceJeton>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OptionsJwt>>((options, optionsJwt) =>
            {
                var jwt = optionsJwt.Value;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Emetteur,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    // Une clé vide lèverait une exception : sans clé, aucun jeton ne peut être validé.
                    IssuerSigningKey = string.IsNullOrEmpty(jwt.Cle)
                        ? null
                        : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Cle)),
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = ServiceJeton.RevendicationNom,
                };
            });

        // Fermé par défaut : toute route sans [AllowAnonymous] exige un jeton, même si on oublie [Authorize].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    /// <summary>
    /// Arrête le démarrage si la clé JWT est absente ou trop courte (sauf dans l'environnement de tests).
    /// </summary>
    /// <exception cref="InvalidOperationException">Si la clé est absente ou fait moins de 32 caractères.</exception>
    public static void VerifierConfigurationJwt(this WebApplication app)
    {
        if (app.Environment.IsEnvironment(EnvironnementTests))
        {
            return;
        }

        var jwt = app.Services.GetRequiredService<IOptions<OptionsJwt>>().Value;
        if (!jwt.CleEstValide)
        {
            throw new InvalidOperationException(
                $"La clé de signature JWT « {OptionsJwt.Section}:Cle » est absente ou fait moins de "
                + $"{OptionsJwt.LongueurMinimaleCle} caractères. En développement : "
                + "dotnet user-secrets set \"Jwt:Cle\" \"<au moins 32 caractères aléatoires>\" "
                + "--project src/JobTracker.Api ; en production : variable d'environnement « Jwt__Cle ».");
        }
    }
}
