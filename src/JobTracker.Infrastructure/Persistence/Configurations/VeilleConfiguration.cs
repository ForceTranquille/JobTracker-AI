using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="Veille"/> vers la table <c>Veilles</c> (villes en JSON dans une colonne).
/// </summary>
internal sealed class VeilleConfiguration : IEntityTypeConfiguration<Veille>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Veille> builder)
    {
        builder.ToTable("Veilles");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();

        builder.Property(v => v.Nom).HasMaxLength(Veille.LongueurMaxNom).IsRequired();
        builder.Property(v => v.MotsCles).HasMaxLength(Veille.LongueurMaxMotsCles).IsRequired();
        builder.Property(v => v.Pays).HasMaxLength(10).IsRequired();
        builder.Property(v => v.Lieux)
            .HasConversion(ConversionListeTexteJson.Convertisseur, ConversionListeTexteJson.Comparateur)
            .IsRequired();
        builder.Property(v => v.Active).IsRequired();
        builder.Property(v => v.CreatedAtUtc).IsRequired();
        builder.Property(v => v.UpdatedAtUtc);
    }
}
