using Microsoft.Extensions.DependencyInjection;

namespace JobTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Étape 3 : MediatR, FluentValidation, behaviors de pipeline, etc. seront enregistrés ici.
        return services;
    }
}
