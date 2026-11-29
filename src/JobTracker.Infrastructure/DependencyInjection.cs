using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Étape 4 : EF Core (DbContext SQL Server via configuration.GetConnectionString("DefaultConnection"))
        // et le service IA Claude (HttpClient typé) seront enregistrés ici.
        return services;
    }
}
