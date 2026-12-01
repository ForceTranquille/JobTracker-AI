using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence;

/// <summary>
/// Contexte EF Core de l'application. Le mappage de chaque entité est défini dans
/// <c>Persistence/Configurations</c> (une classe <see cref="IEntityTypeConfiguration{TEntity}"/> par entité).
/// </summary>
/// <remarks>
/// La configuration reste indépendante du fournisseur : le même modèle fonctionne sur SQL Server
/// (application) et SQLite (tests d'intégration).
/// </remarks>
/// <param name="options">Options du contexte (fournisseur, chaîne de connexion).</param>
public sealed class JobTrackerDbContext(DbContextOptions<JobTrackerDbContext> options) : DbContext(options)
{
    /// <summary>Entreprises.</summary>
    public DbSet<Entreprise> Entreprises => Set<Entreprise>();

    /// <summary>Offres d'emploi (compétences requises et salaire inclus).</summary>
    public DbSet<OffreEmploi> OffresEmploi => Set<OffreEmploi>();

    /// <summary>Profils du chercheur d'emploi (compétences incluses).</summary>
    public DbSet<Profil> Profils => Set<Profil>();

    /// <summary>Candidatures (score inclus ; historique dans une table liée).</summary>
    public DbSet<Candidature> Candidatures => Set<Candidature>();

    /// <summary>Offres suggérées collectées automatiquement (score et compétences inclus).</summary>
    public DbSet<OffreSuggeree> OffresSuggerees => Set<OffreSuggeree>();

    /// <summary>Veilles personnalisées (mots-clés, pays, villes).</summary>
    public DbSet<Veille> Veilles => Set<Veille>();

    /// <summary>Entreprises suivies.</summary>
    public DbSet<EntrepriseSuivie> EntreprisesSuivies => Set<EntrepriseSuivie>();

    /// <summary>Entreprises gardées sous le radar de recrutement.</summary>
    public DbSet<EntrepriseRadar> EntreprisesRadar => Set<EntrepriseRadar>();

    /// <summary>Chronologie des démarches auprès des entreprises du radar.</summary>
    public DbSet<EvenementRadar> EvenementsRadar => Set<EvenementRadar>();

    /// <summary>Relations LinkedIn importées.</summary>
    public DbSet<ContactLinkedIn> ContactsLinkedIn => Set<ContactLinkedIn>();

    /// <summary>Gabarit Word du CV (au plus un).</summary>
    public DbSet<GabaritCv> GabaritsCv => Set<GabaritCv>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(JobTrackerDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
