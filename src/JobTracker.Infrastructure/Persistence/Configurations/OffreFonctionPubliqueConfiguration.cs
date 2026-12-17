using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>Mappage de <see cref="OffreFonctionPublique"/> vers la table <c>OffresFonctionPublique</c>.</summary>
internal sealed class OffreFonctionPubliqueConfiguration : IEntityTypeConfiguration<OffreFonctionPublique>
{
    private const int LongueurMaxEnum = 30;

    /// <summary>Longueur maximale du code de corps d'emploi.</summary>
    private const int LongueurMaxCodeCorps = 50;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OffreFonctionPublique> builder)
    {
        builder.ToTable("OffresFonctionPublique");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.Titre).HasMaxLength(OffreFonctionPublique.LongueurMaxTexte).IsRequired();
        builder.Property(o => o.Organisme).HasMaxLength(OffreFonctionPublique.LongueurMaxTexte).IsRequired();
        builder.Property(o => o.CodeCorps).HasMaxLength(LongueurMaxCodeCorps).IsRequired();
        builder.Property(o => o.Lieu).HasMaxLength(OffreFonctionPublique.LongueurMaxCourt);
        builder.Property(o => o.NumeroOffre).HasMaxLength(OffreFonctionPublique.LongueurMaxCourt);
        builder.Property(o => o.Url).HasMaxLength(OffreFonctionPublique.LongueurMaxUrl);
        builder.Property(o => o.DebutInscription);
        builder.Property(o => o.FinInscription);
        builder.Property(o => o.AnneesExperienceExigees);
        builder.Property(o => o.Exigences).HasMaxLength(OffreFonctionPublique.LongueurMaxExigences);
        builder.Property(o => o.Statut).HasConversion<string>().HasMaxLength(LongueurMaxEnum).IsRequired();
        builder.Property(o => o.Source).HasConversion<string>().HasMaxLength(LongueurMaxEnum).IsRequired();
        builder.Property(o => o.DateCandidature);
        builder.Property(o => o.CreatedAtUtc).IsRequired();
        builder.Property(o => o.UpdatedAtUtc);

        // Calculé à partir du code et du référentiel.
        builder.Ignore(o => o.Corps);

        builder.HasIndex(o => o.NumeroOffre);
    }
}
