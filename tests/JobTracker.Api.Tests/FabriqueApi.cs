using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using JobTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace JobTracker.Api.Tests;

/// <summary>
/// Hôte de test de l'API : environnement « Testing », configuration de test (clé JWT, compte unique,
/// IA factice, offres suggérées d'exemple sans collecte automatique) et base SQLite en mémoire à la place
/// de SQL Server.
/// </summary>
/// <remarks>
/// La connexion SQLite reste ouverte pendant toute la durée de vie de la fabrique : la base en mémoire
/// existe tant qu'elle l'est. Une fabrique est partagée par les tests d'une même classe (<c>IClassFixture</c>).
/// </remarks>
public class FabriqueApi : WebApplicationFactory<Program>
{
    /// <summary>Nom d'utilisateur du compte de test.</summary>
    public const string NomUtilisateur = "test";

    /// <summary>Mot de passe du compte de test.</summary>
    public const string MotDePasse = "MotDePasse!123";

    /// <summary>Clé de signature JWT de test (48 caractères, aucune valeur réelle).</summary>
    private const string CleJwt = "cle-de-test-jobtracker-ai-0123456789abcdefghijkl";

    /// <summary>Tentatives de connexion permises par minute pendant les tests (élevé par défaut).</summary>
    protected virtual int EssaisConnexionParMinute => 10_000;

    private readonly SqliteConnection _connexion = new("DataSource=:memory:");

    /// <summary>Ouvre la connexion SQLite partagée.</summary>
    public FabriqueApi()
    {
        _connexion.Open();
    }

    /// <summary>Crée un client HTTP sans jeton.</summary>
    public HttpClient CreerClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        // HTTPS : comme derrière Azure App Service (la redirection « Https:Rediriger » est désactivée par défaut).
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    /// <summary>Crée un client HTTP connecté avec le compte de test (en-tête « Authorization: Bearer »).</summary>
    public async Task<HttpClient> CreerClientAuthentifieAsync()
    {
        var client = CreerClient();
        var reponse = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { nomUtilisateur = NomUtilisateur, motDePasse = MotDePasse });
        reponse.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        var jeton = json.RootElement.GetProperty("jeton").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return client;
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // UseSetting (et non ConfigureAppConfiguration) : avec l'hébergement minimal, ces valeurs sont
        // transmises comme arguments de ligne de commande et sont donc visibles dès WebApplication.CreateBuilder,
        // avant builder.Build() — AddInfrastructure lit la chaîne de connexion à ce moment-là.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Data Source=:memory:");
        builder.UseSetting("Jwt:Cle", CleJwt);
        builder.UseSetting("Compte:NomUtilisateur", NomUtilisateur);
        builder.UseSetting(
            "Compte:MotDePasseHache",
            new PasswordHasher<string>().HashPassword("compte", MotDePasse));
        builder.UseSetting("Ia:Fournisseur", "Fake");

        // Les tests se connectent souvent : la limite de tentatives est relevée (testée à part, voir SecuriteTests).
        builder.UseSetting("Securite:Connexion:EssaisParMinute", EssaisConnexionParMinute.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Offres suggérées : offres d'exemple (aucune clé Adzuna, même si la machine en définit) et aucune
        // collecte automatique pendant les tests.
        builder.UseSetting("Offres:Adzuna:AppId", string.Empty);
        builder.UseSetting("Offres:Adzuna:AppKey", string.Empty);
        builder.UseSetting("Offres:Collecte:Active", "false");
        // Aucune requête au Guichet-Emplois pendant les tests : la source n'est pas enregistrée.
        builder.UseSetting("Offres:GuichetEmplois:Active", "false");

        // Radar : aucun téléchargement des contrats publics du SEAO pendant les tests.
        builder.UseSetting("Radar:Seao:Active", "false");

        builder.ConfigureTestServices(services =>
        {
            // Retire l'enregistrement SQL Server : les options du contexte et, depuis EF Core 9,
            // les IDbContextOptionsConfiguration<JobTrackerDbContext> qui portent l'appel à UseSqlServer.
            var descripteurs = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<JobTrackerDbContext>)
                    || (d.ServiceType.IsGenericType
                        && d.ServiceType.GetGenericTypeDefinition().Name == "IDbContextOptionsConfiguration`1"
                        && d.ServiceType.GenericTypeArguments[0] == typeof(JobTrackerDbContext)))
                .ToList();

            foreach (var descripteur in descripteurs)
            {
                services.Remove(descripteur);
            }

            services.AddDbContext<JobTrackerDbContext>(options => options.UseSqlite(_connexion));
        });
    }

    /// <inheritdoc />
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<JobTrackerDbContext>().Database.EnsureCreated();

        return host;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connexion.Dispose();
        }
    }
}
