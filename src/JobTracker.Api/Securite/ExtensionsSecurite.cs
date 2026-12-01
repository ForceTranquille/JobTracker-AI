using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JobTracker.Api.Securite;

/// <summary>
/// Protections HTTP de l'API : limite des tentatives de connexion et en-têtes de sécurité (dont la CSP).
/// </summary>
public static class ExtensionsSecurite
{
    /// <summary>Nom de la politique de limite de débit appliquée à <c>POST /api/auth/connexion</c>.</summary>
    public const string PolitiqueConnexion = "connexion";

    /// <summary>Clé de configuration du nombre de tentatives de connexion permises par minute.</summary>
    public const string CleEssaisParMinute = "Securite:Connexion:EssaisParMinute";

    /// <summary>Valeur par défaut : assez pour quelques fautes de frappe, trop peu pour deviner un mot de passe.</summary>
    public const int EssaisParMinuteParDefaut = 10;

    /// <summary>
    /// Plafond global (toutes adresses confondues) = limite par adresse × ce facteur : il borne une attaque qui
    /// changerait d'adresse à chaque essai, sans qu'un seul client puisse bloquer le propriétaire du compte.
    /// </summary>
    public const int FacteurPlafondGlobal = 6;

    /// <summary>Chemin limité par le plafond global.</summary>
    public const string CheminConnexion = "/api/auth/connexion";

    /// <summary>
    /// Politique de sécurité du contenu de l'application Angular : scripts et données de la même origine
    /// seulement. Les styles en ligne restent permis (styles des composants Angular, impression du CV et de
    /// la lettre dans un cadre). <c>frame-ancestors 'self'</c> : aucun autre site ne peut afficher l'application
    /// dans un cadre, mais le cadre d'impression de la même origine fonctionne.
    /// </summary>
    public const string PolitiqueContenu =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; "
        + "font-src 'self' data:; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; "
        + "frame-ancestors 'self'";

    /// <summary>
    /// Limite les tentatives de connexion à deux niveaux : par adresse du client (un attaquant ne bloque que
    /// lui-même) et un plafond global plus haut (l'adresse transmise par un proxy peut être falsifiée : changer
    /// d'adresse à chaque essai ne permet pas de dépasser ce plafond).
    /// </summary>
    public static IServiceCollection AddSecuriteApi(this IServiceCollection services, IConfiguration configuration)
    {
        var essaisParMinute = configuration.GetValue(CleEssaisParMinute, EssaisParMinuteParDefaut);

        var parAdresse = Math.Max(1, essaisParMinute);
        var plafond = parAdresse * FacteurPlafondGlobal;

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(PolitiqueConnexion, contexte => RateLimitPartition.GetFixedWindowLimiter(
                contexte.Connection.RemoteIpAddress?.ToString() ?? "inconnue",
                _ => FenetreUneMinute(parAdresse)));

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexte =>
                contexte.Request.Path.Equals(CheminConnexion, StringComparison.OrdinalIgnoreCase)
                    ? RateLimitPartition.GetFixedWindowLimiter("connexion-global", _ => FenetreUneMinute(plafond))
                    : RateLimitPartition.GetNoLimiter("aucune"));

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (contexte, jeton) =>
            {
                var reponse = contexte.HttpContext.Response;
                if (contexte.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delai))
                {
                    reponse.Headers.RetryAfter =
                        ((int)Math.Ceiling(delai.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                await reponse.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Trop de tentatives de connexion.",
                        Detail = "Réessayez dans une minute.",
                        Instance = contexte.HttpContext.Request.Path,
                    },
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: jeton);
            };
        });

        return services;
    }

    private static FixedWindowRateLimiterOptions FenetreUneMinute(int permis) => new()
    {
        PermitLimit = permis,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0,
    };

    /// <summary>
    /// Ajoute les en-têtes de sécurité à chaque réponse. La CSP n'est pas posée sur la documentation de l'API
    /// (Scalar, en développement seulement), qui charge ses propres scripts.
    /// </summary>
    public static IApplicationBuilder UseEntetesSecurite(this IApplicationBuilder app) =>
        app.Use(async (contexte, suivant) =>
        {
            // Posés au moment d'envoyer la réponse : le gestionnaire d'exceptions vide les en-têtes déjà posés,
            // les réponses 500 les reçoivent donc aussi.
            contexte.Response.OnStarting(() =>
            {
                AppliquerEntetes(contexte);
                return Task.CompletedTask;
            });

            await suivant(contexte);
        });

    private static void AppliquerEntetes(HttpContext contexte)
    {
        var entetes = contexte.Response.Headers;
        entetes.XContentTypeOptions = "nosniff";
        entetes.XFrameOptions = "SAMEORIGIN";
        entetes["Referrer-Policy"] = "no-referrer";
        entetes["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
        entetes["Cross-Origin-Opener-Policy"] = "same-origin";

        var chemin = contexte.Request.Path;
        if (!chemin.StartsWithSegments("/scalar") && !chemin.StartsWithSegments("/openapi"))
        {
            entetes.ContentSecurityPolicy = PolitiqueContenu;
        }
    }
}
