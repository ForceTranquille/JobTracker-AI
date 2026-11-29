using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Infrastructure.Ia;
using JobTracker.Infrastructure.Persistence;
using JobTracker.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure;

/// <summary>
/// Enregistrement des services de la couche Infrastructure dans le conteneur d'injection de dépendances.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Nom de la chaîne de connexion à la base de données.</summary>
    public const string NomChaineConnexion = "DefaultConnection";

    /// <summary>
    /// Enregistre EF Core (SQL Server), les dépôts, l'unité de travail et le service d'IA
    /// (factice ou Claude selon <c>Ia:Fournisseur</c>).
    /// </summary>
    /// <exception cref="InvalidOperationException">Si la chaîne de connexion est absente ou vide.</exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var chaineConnexion = configuration.GetConnectionString(NomChaineConnexion);
        if (string.IsNullOrWhiteSpace(chaineConnexion))
        {
            throw new InvalidOperationException(
                $"La chaîne de connexion « {NomChaineConnexion} » est absente ou vide. Renseignez "
                + $"« ConnectionStrings:{NomChaineConnexion} » dans appsettings.Development.json, "
                + "dans les secrets utilisateur ou dans une variable d'environnement.");
        }

        // Nouvelles tentatives sur les erreurs transitoires de SQL Server (réveil d'une base Azure SQL serverless
        // en pause, conteneur SQL Server encore en démarrage, coupure réseau brève).
        services.AddDbContext<JobTrackerDbContext>(options =>
            options.UseSqlServer(chaineConnexion, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IEntrepriseRepository, EntrepriseRepository>();
        services.AddScoped<IOffreEmploiRepository, OffreEmploiRepository>();
        services.AddScoped<IProfilRepository, ProfilRepository>();
        services.AddScoped<ICandidatureRepository, CandidatureRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        AjouterServiceIa(services, configuration);

        return services;
    }

    private static void AjouterServiceIa(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(OptionsIa.Section);
        services.Configure<OptionsIa>(section);

        var fournisseur = section[nameof(OptionsIa.Fournisseur)];

        if (string.Equals(fournisseur, OptionsIa.FournisseurClaude, StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IServiceIa, ClaudeServiceIa>((fournisseurServices, client) =>
            {
                var options = fournisseurServices.GetRequiredService<IOptions<OptionsIa>>().Value;
                client.BaseAddress = new Uri(options.UrlBase, UriKind.Absolute);
                client.Timeout = TimeSpan.FromSeconds(120);
            });
        }
        else
        {
            services.AddSingleton<IServiceIa, FakeServiceIa>();
        }
    }
}
