using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace JobTracker.Api.OpenApi;

/// <summary>
/// Déclare le schéma de sécurité « Bearer » (JWT) dans le document OpenAPI et l'applique à chaque
/// opération, afin que Scalar propose de saisir le jeton obtenu par <c>POST /api/auth/connexion</c>.
/// </summary>
internal sealed class TransformateurSecuriteBearer : IOpenApiDocumentTransformer
{
    /// <summary>Nom du schéma de sécurité dans le document.</summary>
    public const string NomSchema = "Bearer";

    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[NomSchema] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Jeton JWT obtenu par POST /api/auth/connexion.",
        };

        var operations = document.Paths.Values
            .Where(chemin => chemin.Operations is not null)
            .SelectMany(chemin => chemin.Operations!.Values);

        foreach (var operation in operations)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(NomSchema, document)] = [],
            });
        }

        return Task.CompletedTask;
    }
}
