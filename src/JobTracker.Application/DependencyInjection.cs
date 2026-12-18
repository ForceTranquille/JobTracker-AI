using FluentValidation;
using JobTracker.Application.Common.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JobTracker.Application;

/// <summary>
/// Enregistrement des services de la couche Application dans le conteneur d'injection de dépendances.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Enregistre MediatR (gestionnaires de commandes et de requêtes), le pipeline de validation,
    /// les validateurs FluentValidation et le fournisseur de temps.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<Features.Recapitulatif.ConstructeurRecapitulatif>();
        services.AddScoped<Features.FonctionPublique.EvaluationOffres>();
        services.AddScoped<Features.Candidatures.CalculerScore.ActualisateurScores>();

        // Horloge système par défaut ; les tests peuvent enregistrer leur propre TimeProvider avant cet appel.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
