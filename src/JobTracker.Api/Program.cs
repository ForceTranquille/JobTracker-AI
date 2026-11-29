using System.Text.Json.Serialization;
using JobTracker.Api.Authentification;
using JobTracker.Api.Erreurs;
using JobTracker.Application;
using JobTracker.Infrastructure;
using JobTracker.Infrastructure.Persistence;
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

var originesAutorisees = builder.Configuration.GetSection("Cors:OriginesAutorisees").Get<string[]>();
if (originesAutorisees is null || originesAutorisees.Length == 0)
{
    originesAutorisees = ["http://localhost:4200"];
}

builder.Services.AddCors(options => options.AddPolicy(PolitiqueCorsFrontend, politique => politique
    .WithOrigins(originesAutorisees)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Arrêt immédiat si la clé JWT est absente ou trop courte (sauf dans l'environnement « Testing »).
app.VerifierConfigurationJwt();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("JobTracker-AI API"));

    // Applique les migrations en attente au démarrage (développement seulement).
    // La garde Any() permet de démarrer l'API avant la création de la première migration.
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<JobTrackerDbContext>();
        if (db.Database.GetMigrations().Any())
        {
            db.Database.Migrate();
        }
    }
}

app.UseExceptionHandler();

// En développement, le profil « http » n'a pas de port HTTPS : la redirection n'aurait pas de cible.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors(PolitiqueCorsFrontend);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
