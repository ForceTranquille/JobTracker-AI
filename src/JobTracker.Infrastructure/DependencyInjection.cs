using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Abstractions.ContratsPublics;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Options;
using JobTracker.Infrastructure.Alertes;
using JobTracker.Infrastructure.ContratsPublics;
using JobTracker.Infrastructure.Ia;
using JobTracker.Infrastructure.Offres;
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
    /// Enregistre EF Core (SQL Server), les dépôts, l'unité de travail, le service d'IA
    /// (factice ou Claude selon <c>Ia:Fournisseur</c>), les sources des offres suggérées (Adzuna si ses clés sont
    /// configurées, sinon les offres d'exemple ; Jooble en plus si au moins une clé Jooble est configurée ; le
    /// Guichet-Emplois, sans clé, sauf si <c>Offres:GuichetEmplois:Active</c> vaut false), la
    /// collecte quotidienne et les alertes (courriel et ntfy, chacun actif seulement s'il est configuré).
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
        services.AddScoped<IOffreSuggereeRepository, OffreSuggereeRepository>();
        services.AddScoped<IVeilleRepository, VeilleRepository>();
        services.AddScoped<IEntrepriseSuivieRepository, EntrepriseSuivieRepository>();
        services.AddScoped<IGabaritCvRepository, GabaritCvRepository>();
        services.AddScoped<IDiplomeRepository, DiplomeRepository>();
        services.AddScoped<IOffreFonctionPubliqueRepository, OffreFonctionPubliqueRepository>();
        services.AddScoped<IEntrepriseRadarRepository, EntrepriseRadarRepository>();
        services.AddScoped<IContactLinkedInRepository, ContactLinkedInRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        AjouterServiceIa(services, configuration);
        AjouterOffresSuggerees(services, configuration);
        AjouterContratsPublics(services, configuration);
        AjouterAlertes(services, configuration);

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

    private static void AjouterAlertes(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OptionsAlertes>(configuration.GetSection(OptionsAlertes.Section));
        services.Configure<OptionsRecapitulatif>(configuration.GetSection(OptionsRecapitulatif.Section));

        var sectionCourriel = configuration.GetSection(OptionsCourriel.Section);
        services.Configure<OptionsCourriel>(sectionCourriel);
        if (sectionCourriel.Get<OptionsCourriel>()?.EstConfiguree == true)
        {
            services.AddSingleton<ICanalAlerte, CanalCourriel>();
        }

        var sectionNtfy = configuration.GetSection(OptionsNtfy.Section);
        services.Configure<OptionsNtfy>(sectionNtfy);
        if (sectionNtfy.Get<OptionsNtfy>()?.EstConfiguree == true)
        {
            services.AddHttpClient<ICanalAlerte, CanalNtfy>(
                CanalNtfy.NomCanal,
                (fournisseurServices, client) =>
                {
                    var options = fournisseurServices.GetRequiredService<IOptions<OptionsNtfy>>().Value;
                    var serveur = string.IsNullOrWhiteSpace(options.Serveur) ? OptionsNtfy.ServeurParDefaut : options.Serveur.Trim();
                    client.BaseAddress = new Uri(serveur.EndsWith('/') ? serveur : serveur + "/", UriKind.Absolute);
                    client.Timeout = TimeSpan.FromSeconds(15);
                })
                // Le sujet ntfy fait office de secret : aucun journal d'IHttpClientFactory.
                .RemoveAllLoggers();
        }

        services.AddScoped<IServiceAlertes, ServiceAlertes>();
    }

    /// <summary>
    /// Signal « contrats publics » du radar : données ouvertes du SEAO, lues au besoin et gardées en mémoire.
    /// </summary>
    private static void AjouterContratsPublics(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OptionsSeao>(configuration.GetSection(OptionsSeao.Section));
        services.AddSingleton<MemoireContratsPublics>();
        services.AddHttpClient<IServiceContratsPublics, ServiceContratsPublicsSeao>(client =>
        {
            // Le délai est celui du service (OptionsSeao.DelaiMaxSecondes), propre au téléchargement.
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("JobTracker-AI/1.0");
        })
        // Les redirections sont suivies à la main : chaque adresse est vérifiée avant d'être appelée.
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
    }

    private static void AjouterOffresSuggerees(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OptionsCollecte>(configuration.GetSection(OptionsCollecte.Section));

        var sectionAdzuna = configuration.GetSection(OptionsAdzuna.Section);
        services.Configure<OptionsAdzuna>(sectionAdzuna);

        var adzunaConfiguree = !string.IsNullOrWhiteSpace(sectionAdzuna[nameof(OptionsAdzuna.AppId)])
            && !string.IsNullOrWhiteSpace(sectionAdzuna[nameof(OptionsAdzuna.AppKey)]);

        if (adzunaConfiguree)
        {
            // Clients nommés distincts : sans nom, les deux sources partageraient le client « IFournisseurOffres »
            // et sa configuration (adresse de base).
            services.AddHttpClient<IFournisseurOffres, AdzunaFournisseurOffres>(
                AdzunaFournisseurOffres.NomSource,
                (fournisseurServices, client) =>
                {
                    var options = fournisseurServices.GetRequiredService<IOptions<OptionsAdzuna>>().Value;
                    client.BaseAddress = new Uri(options.UrlBase, UriKind.Absolute);
                    client.Timeout = TimeSpan.FromSeconds(30);
                })
                // Les clés sont dans la chaîne de requête : aucun journal d'IHttpClientFactory (qui écrit l'URL).
                .RemoveAllLoggers();
        }
        else
        {
            services.AddSingleton<IFournisseurOffres, FournisseurOffresExemple>();
        }

        // Jooble : deuxième source (Maroc, Golfe…), active dès qu'une clé est configurée.
        var sectionJooble = configuration.GetSection(OptionsJooble.Section);
        services.Configure<OptionsJooble>(sectionJooble);
        var joobleConfiguree = !string.IsNullOrWhiteSpace(sectionJooble[nameof(OptionsJooble.Cle)])
            || sectionJooble.GetSection(nameof(OptionsJooble.Cles)).GetChildren().Any(c => !string.IsNullOrWhiteSpace(c.Value));

        if (joobleConfiguree)
        {
            services.AddHttpClient<IFournisseurOffres, JoobleFournisseurOffres>(
                JoobleFournisseurOffres.NomSource,
                client =>
                {
                    // Pas d'adresse de base : chaque requête vise le site Jooble de son pays (OptionsJooble.UrlDuPays).
                    client.Timeout = TimeSpan.FromSeconds(30);
                })
                // La clé fait partie de l'URL : aucun journal d'IHttpClientFactory (qui écrit l'URL).
                .RemoveAllLoggers();
        }

        // Guichet-Emplois : flux public du gouvernement du Canada, sans clé, actif sauf avis contraire.
        var sectionGuichet = configuration.GetSection(OptionsGuichetEmplois.Section);
        services.Configure<OptionsGuichetEmplois>(sectionGuichet);
        if (sectionGuichet.GetValue(nameof(OptionsGuichetEmplois.Active), defaultValue: true))
        {
            services.AddHttpClient<IFournisseurOffres, GuichetEmploisFournisseurOffres>(
                GuichetEmploisFournisseurOffres.NomSource,
                client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("JobTracker-AI/1.0");
                });
        }

        services.AddHostedService<CollecteQuotidienneService>();
    }
}
