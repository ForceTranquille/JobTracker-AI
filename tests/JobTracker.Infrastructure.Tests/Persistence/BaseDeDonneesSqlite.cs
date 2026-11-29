using JobTracker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Tests.Persistence;

/// <summary>
/// Base SQLite en mémoire pour les tests d'intégration de la persistance.
/// La connexion reste ouverte pendant toute la durée de vie de l'instance : la base existe tant qu'elle l'est.
/// </summary>
/// <remarks>
/// xUnit crée une instance de la classe de test par test : chaque test dispose donc d'une base vierge.
/// Chaque appel à <see cref="CreerContexte"/> retourne un nouveau contexte (sans cache d'entités), ce qui
/// permet de vérifier qu'une donnée relue a bien été enregistrée en base.
/// </remarks>
public sealed class BaseDeDonneesSqlite : IDisposable
{
    private readonly SqliteConnection _connexion;
    private readonly DbContextOptions<JobTrackerDbContext> _options;

    /// <summary>Ouvre la connexion et crée le schéma à partir du modèle EF Core.</summary>
    public BaseDeDonneesSqlite()
    {
        _connexion = new SqliteConnection("DataSource=:memory:");
        _connexion.Open();

        _options = new DbContextOptionsBuilder<JobTrackerDbContext>()
            .UseSqlite(_connexion)
            .Options;

        using var contexte = CreerContexte();
        contexte.Database.EnsureCreated();
    }

    /// <summary>Crée un nouveau contexte relié à la base en mémoire.</summary>
    public JobTrackerDbContext CreerContexte() => new(_options);

    /// <inheritdoc />
    public void Dispose() => _connexion.Dispose();
}
