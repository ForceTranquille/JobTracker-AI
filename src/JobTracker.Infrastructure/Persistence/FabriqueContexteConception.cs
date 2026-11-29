using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JobTracker.Infrastructure.Persistence;

/// <summary>
/// Fabrique du contexte utilisée par les outils <c>dotnet ef</c> (migrations, vérification du modèle), à la place
/// du démarrage de l'API : les commandes ne dépendent ainsi ni des secrets de l'API (clé JWT, compte), ni de sa
/// configuration.
/// </summary>
/// <remarks>
/// <para>
/// Chaîne de connexion : la variable d'environnement <c>ConnectionStrings__DefaultConnection</c> si elle est définie,
/// sinon la base LocalDB de développement (la même que <c>appsettings.Development.json</c>). Les commandes
/// <c>migrations add</c>, <c>migrations list --no-connect</c> et <c>migrations has-pending-model-changes</c> n'ouvrent
/// aucune connexion : elles fonctionnent en intégration continue, sans SQL Server. <c>database update</c> vise
/// cette chaîne ; l'option <c>--connection "…"</c> permet d'en choisir une autre.
/// </para>
/// <para>
/// Le modèle est identique à celui de l'application : mêmes configurations
/// (<see cref="JobTrackerDbContext.OnModelCreating"/>) et même fournisseur (SQL Server).
/// </para>
/// </remarks>
public sealed class FabriqueContexteConception : IDesignTimeDbContextFactory<JobTrackerDbContext>
{
    /// <summary>Base LocalDB de développement, utilisée si aucune variable d'environnement n'est définie.</summary>
    public const string ChaineConnexionParDefaut =
        @"Server=(localdb)\mssqllocaldb;Database=JobTrackerAi;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    /// <summary>Variable d'environnement lue en priorité (même nom que la configuration de l'API).</summary>
    public const string VariableChaineConnexion = "ConnectionStrings__DefaultConnection";

    /// <inheritdoc />
    public JobTrackerDbContext CreateDbContext(string[] args)
    {
        var chaineConnexion = Environment.GetEnvironmentVariable(VariableChaineConnexion);
        if (string.IsNullOrWhiteSpace(chaineConnexion))
        {
            chaineConnexion = ChaineConnexionParDefaut;
        }

        var options = new DbContextOptionsBuilder<JobTrackerDbContext>()
            .UseSqlServer(chaineConnexion, sql => sql.EnableRetryOnFailure())
            .Options;

        return new JobTrackerDbContext(options);
    }
}
