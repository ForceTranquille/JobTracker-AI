using System.Text.Json.Serialization;
using JobTracker.Api.Authentification;
using JobTracker.Api.Erreurs;
using JobTracker.Api.Frontend;
using JobTracker.Api.Securite;
using JobTracker.Application;
using JobTracker.Infrastructure;
using JobTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

// Utilitaire ponctuel : « dotnet run --project src/JobTracker.Api -- hacher-mot-de-passe <motdepasse> »
// affiche le hachage à enregistrer dans « Compte:MotDePasseHache » (secrets utilisateur), puis s'arrête.
if (args.Length == 2 && args[0] == "hacher-mot-de-passe")
{
    Console.WriteLine(HachageMotDePasse.Hacher(args[1]));
    return;
}

const string PolitiqueCorsFrontend = "Frontend";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options =>
    {
        // La validation des données relève de la couche Application (FluentValidation, messages en français) :
        // on n'ajoute pas de [Required] implicite sur les propriétés de référence non nullables.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

builder.Services.AddExceptionHandler<GestionnaireExceptions>();
builder.Services.AddProblemDetails();

builder.Services.AddAuthentificationJwt();
builder.Services.AddSecuriteApi(builder.Configuration);

var originesAutorisees = builder.Configuration.GetSection("Cors:OriginesAutorisees").Get<string[]>();
if (originesAutorisees is null || originesAutorisees.Length == 0)
{
    originesAutorisees = ["http://localhost:4200"];
}

builder.Services.AddCors(options => options.AddPolicy(PolitiqueCorsFrontend, politique => politique
    .WithOrigins(originesAutorisees)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// Derrière le proxy d'Azure App Service (ou tout autre proxy inverse qui termine TLS), le schéma d'origine
// (https) et l'adresse du client arrivent dans X-Forwarded-Proto et X-Forwarded-For. Les listes de proxys
// et de réseaux connus sont vidées car l'adresse du proxy d'App Service n'est pas fixe : seul ce proxy peut
// joindre le conteneur ou l'application. Conséquence assumée : sans proxy devant l'application, un client
// pourrait falsifier ces en-têtes ; l'application ne fonde aucune décision de sécurité sur l'adresse IP.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddApplicationAngular();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Arrêt immédiat si la clé JWT est absente ou trop courte (sauf dans l'environnement « Testing »).
app.VerifierConfigurationJwt();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("JobTracker-AI API"));
}

// Migrations au démarrage : activées par « Database:AppliquerMigrationsAuDemarrage » (true dans
// appsettings.Development.json et dans docker-compose / Azure, false par défaut), jamais dans l'environnement
// « Testing » (les tests créent leur base SQLite eux-mêmes). La garde Any() permet de démarrer l'API avant la
// création de la première migration.
if (app.Configuration.GetValue<bool>("Database:AppliquerMigrationsAuDemarrage")
    && !app.Environment.IsEnvironment(ExtensionsAuthentification.EnvironnementTests))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<JobTrackerDbContext>();
    if (db.Database.GetMigrations().Any())
    {
        db.Database.Migrate();
    }
}

// En premier : les middlewares suivants (redirection HTTPS, journaux) voient le schéma et l'adresse d'origine.
app.UseForwardedHeaders();

// En-têtes de sécurité (CSP, nosniff, cadres…) sur toutes les réponses, posés à l'envoi (erreurs 500 comprises).
app.UseEntetesSecurite();

app.UseExceptionHandler();

// HSTS : le navigateur n'utilisera plus que HTTPS pour ce site (ignoré en HTTP local). Pas en développement.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Redirection HTTPS désactivée par défaut : dans un conteneur ou sur Azure App Service, l'application écoute
// en HTTP (port 8080) et TLS est terminé en amont (App Service impose HTTPS avec « httpsOnly »).
// Activer « Https:Rediriger » seulement si l'application est exposée directement avec un port HTTPS.
if (app.Configuration.GetValue<bool>("Https:Rediriger"))
{
    app.UseHttpsRedirection();
}

// Application Angular compilée (wwwroot), servie seulement si wwwroot/index.html existe (image Docker, Azure).
app.UtiliserApplicationAngular();

app.UseCors(PolitiqueCorsFrontend);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Fermé par défaut : tout contrôleur exige un jeton, même si on oublie [Authorize] ; seule la connexion
// ([AllowAnonymous]) y échappe. Une politique « fallback » globale aurait aussi transformé les 404 et 405
// des routes inconnues en 401.
app.MapControllers().RequireAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
