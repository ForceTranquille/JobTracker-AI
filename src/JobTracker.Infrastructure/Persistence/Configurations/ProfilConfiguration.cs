using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="Profil"/> vers la table <c>Profils</c>, avec ses compétences
/// (table <c>ProfilCompetences</c>).
/// </summary>
internal sealed class ProfilConfiguration : IEntityTypeConfiguration<Profil>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Profil> builder)
    {
        builder.ToTable("Profils");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.NomComplet).HasMaxLength(Profil.LongueurMaxTexteCourt).IsRequired();
        builder.Property(p => p.Titre).HasMaxLength(Profil.LongueurMaxTexteCourt).IsRequired();
        builder.Property(p => p.ResumeCv).IsRequired();
        builder.Property(p => p.AnneesExperience);
        builder.Property(p => p.Courriel).HasMaxLength(Profil.LongueurMaxCoordonnee);
        builder.Property(p => p.Telephone).HasMaxLength(Profil.LongueurMaxTelephone);
        builder.Property(p => p.Localite).HasMaxLength(Profil.LongueurMaxCoordonnee);
        builder.Property(p => p.LinkedIn).HasMaxLength(Profil.LongueurMaxAdresseWeb);
        builder.Property(p => p.SiteWeb).HasMaxLength(Profil.LongueurMaxAdresseWeb);
        builder.Property(p => p.CreatedAtUtc).IsRequired();
        builder.Property(p => p.UpdatedAtUtc);

        builder.OwnsMany(p => p.Competences, competence =>
        {
            competence.ToTable("ProfilCompetences");
            competence.WithOwner().HasForeignKey("ProfilId");
            competence.Property<int>("Id");
            competence.HasKey("Id");

            competence.Property(c => c.Nom).HasMaxLength(Competence.LongueurMaxNom).IsRequired();
            competence.Property(c => c.AnneesExperience);
        });

        builder.Navigation(p => p.Competences)
            .HasField("_competences")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
