using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>Mappage de <see cref="Diplome"/> vers la table <c>Diplomes</c>.</summary>
internal sealed class DiplomeConfiguration : IEntityTypeConfiguration<Diplome>
{
    private const int LongueurMaxEnum = 30;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Diplome> builder)
    {
        builder.ToTable("Diplomes");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.Property(d => d.Titre).HasMaxLength(Diplome.LongueurMaxTexte).IsRequired();
        builder.Property(d => d.Etablissement).HasMaxLength(Diplome.LongueurMaxTexte).IsRequired();
        builder.Property(d => d.Pays).HasMaxLength(Diplome.LongueurMaxPays).IsRequired();
        builder.Property(d => d.AnneeObtention);
        builder.Property(d => d.Niveau).HasConversion<string>().HasMaxLength(LongueurMaxEnum).IsRequired();
        builder.Property(d => d.Domaine).HasMaxLength(Diplome.LongueurMaxTexte);
        builder.Property(d => d.NiveauEquivalence).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(d => d.CreatedAtUtc).IsRequired();
        builder.Property(d => d.UpdatedAtUtc);

        // Calculés à partir des autres colonnes.
        builder.Ignore(d => d.EstObtenuAuCanada);
        builder.Ignore(d => d.NiveauReconnu);
    }
}
