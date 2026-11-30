using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace JobTracker.Api.Erreurs;

/// <summary>
/// Traduit les exceptions non gérées en réponses <c>application/problem+json</c> (RFC 9457) :
/// <list type="bullet">
/// <item><see cref="ValidationApplicationException"/> → 400, avec l'extension <c>errors</c> (messages par propriété) ;</item>
/// <item><see cref="NotFoundException"/> → 404 ;</item>
/// <item><see cref="DomainException"/> → 422 (règle métier violée) ;</item>
/// <item><see cref="ServiceIaIndisponibleException"/> → 503, avec le message (sans secret) en détail ;</item>
/// <item><see cref="FournisseurOffresIndisponibleException"/> → 503 (source des offres suggérées), idem ;</item>
/// <item>toute autre exception → 500, sans détail technique hors de l'environnement de développement.</item>
/// </list>
/// </summary>
/// <param name="problemDetailsService">Service d'écriture des <see cref="ProblemDetails"/>.</param>
/// <param name="environnement">Environnement d'exécution (détails techniques en développement seulement).</param>
/// <param name="logger">Journal.</param>
public sealed class GestionnaireExceptions(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environnement,
    ILogger<GestionnaireExceptions> logger) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = exception switch
        {
            ValidationApplicationException validation => CreerValidation(validation),
            NotFoundException introuvable => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Ressource introuvable.",
                Detail = introuvable.Message,
            },
            DomainException domaine => new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Règle métier non respectée.",
                Detail = domaine.Message,
            },
            ServiceIaIndisponibleException ia => new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Service d'IA indisponible",
                Detail = ia.Message,
            },
            FournisseurOffresIndisponibleException fournisseur => new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Source d'offres indisponible",
                Detail = fournisseur.Message,
            },
            _ => CreerErreurInterne(exception),
        };

        var statut = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        if (statut >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Erreur non gérée lors du traitement de {Methode} {Chemin}.",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Requête {Methode} {Chemin} refusée ({Statut}) : {Message}",
                httpContext.Request.Method, httpContext.Request.Path, statut, exception.Message);
        }

        problemDetails.Instance = httpContext.Request.Path;
        httpContext.Response.StatusCode = statut;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
        });
    }

    private static ProblemDetails CreerValidation(ValidationApplicationException exception)
    {
        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Une ou plusieurs erreurs de validation sont survenues.",
        };
        problemDetails.Extensions["errors"] = exception.Erreurs;
        return problemDetails;
    }

    private ProblemDetails CreerErreurInterne(Exception exception) => new()
    {
        Status = StatusCodes.Status500InternalServerError,
        Title = "Une erreur interne est survenue.",
        Detail = environnement.IsDevelopment() ? exception.ToString() : null,
    };
}
