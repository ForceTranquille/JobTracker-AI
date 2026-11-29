using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="OffreEmploi"/> vers la table <c>OffresEmploi</c>, avec le salaire (colonnes
/// <c>Salaire_*</c> de la même table) et les compétences requises (table <c>OffreEmploiCompetences</c>).
/// </summary>
internal sealed class OffreEmploiConfiguration : IEntityTypeConfiguration<OffreEmploi>
{
    /// <summary>Longueur maximale des colonnes d'énumération stockées en texte.</summary>
    private const int LongueurMaxEnum = 30;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OffreEmploi> builder)
    {
        builder.ToTable("OffresEmploi");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.Titre).HasMaxLength(OffreEmploi.LongueurMaxTitre).IsRequired();
        builder.Property(o => o.Description).IsRequired();
        builder.Property(o => o.Url).HasMaxLength(OffreEmploi.LongueurMaxUrl);
        builder.Property(o => o.Localisation).HasMaxLength(OffreEmploi.LongueurMaxLocalisation);
        builder.Property(o => o.TypeEmploi).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(o => o.ModeTravail).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(o => o.DatePublication);
        builder.Property(o => o.CreatedAtUtc).IsRequired();
        builder.Property(o => o.UpdatedAtUtc);

        // Clé étrangère sans navigation : l'offre ne référence son entreprise que par identifiant.
        builder.HasOne<Entreprise>()
            .WithMany()
            .HasForeignKey(o => o.EntrepriseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Objet valeur facultatif stocké dans la table de l'offre. Les propriétés sans accesseur set
        // doivent être déclarées explicitement ; EF les alimente via le constructeur privé de Salaire.
        builder.OwnsOne(o => o.Salaire, salaire =>
        {
            salaire.Property(s => s.Minimum).HasColumnName("Salaire_Minimum").HasPrecision(18, 2);
            salaire.Property(s => s.Maximum).HasColumnName("Salaire_Maximum").HasPrecision(18, 2);
            salaire.Property(s => s.Devise).HasColumnName("Salaire_Devise").HasMaxLength(3).IsRequired();
        });

        // Collection d'objets valeur dans une table dédiée, avec une clé technique entière en propriété cachée.
        builder.OwnsMany(o => o.Competences, competence =>
        {
            competence.ToTable("OffreEmploiCompetences");
            competence.WithOwner().HasForeignKey("OffreEmploiId");
            competence.Property<int>("Id");
            competence.HasKey("Id");

            competence.Property(c => c.Nom).HasMaxLength(CompetenceRequise.LongueurMaxNom).IsRequired();
            competence.Property(c => c.Importance).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
            competence.Property(c => c.AnneesMinimum);
        });

        // La propriété publique est en lecture seule : EF passe par le champ privé _competences.
        builder.Navigation(o => o.Competences)
            .HasField("_competences")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
