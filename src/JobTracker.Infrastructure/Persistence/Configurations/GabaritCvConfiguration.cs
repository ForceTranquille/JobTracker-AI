using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="GabaritCv"/> vers la table <c>GabaritsCv</c>. Le fichier est rangé dans sa propre
/// table pour ne jamais être chargé avec le profil.
/// </summary>
internal sealed class GabaritCvConfiguration : IEntityTypeConfiguration<GabaritCv>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GabaritCv> builder)
    {
        builder.ToTable("GabaritsCv");

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.Property(g => g.NomFichier).HasMaxLength(GabaritCv.LongueurMaxNomFichier).IsRequired();
        builder.Property(g => g.Contenu).IsRequired();
        builder.Property(g => g.TailleOctets).IsRequired();
        builder.Property(g => g.CreatedAtUtc).IsRequired();
        builder.Property(g => g.UpdatedAtUtc);
    }
}
