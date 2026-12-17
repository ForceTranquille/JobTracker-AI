using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="PieceDiplome"/> vers la table <c>PiecesDiplomes</c>. Les fichiers sont dans leur propre table,
/// pour que la liste des diplômes ne les charge jamais, et partent avec leur diplôme (suppression en cascade).
/// </summary>
internal sealed class PieceDiplomeConfiguration : IEntityTypeConfiguration<PieceDiplome>
{
    private const int LongueurMaxEnum = 30;

    /// <summary>Longueur maximale d'un type MIME.</summary>
    private const int LongueurMaxTypeContenu = 100;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PieceDiplome> builder)
    {
        builder.ToTable("PiecesDiplomes");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Type).HasConversion<string>().HasMaxLength(LongueurMaxEnum).IsRequired();
        builder.Property(p => p.NomFichier).HasMaxLength(FichierJustificatif.LongueurMaxNomFichier).IsRequired();
        builder.Property(p => p.TypeContenu).HasMaxLength(LongueurMaxTypeContenu).IsRequired();
        builder.Property(p => p.Contenu).IsRequired();
        builder.Property(p => p.TailleOctets).IsRequired();
        builder.Property(p => p.CreatedAtUtc).IsRequired();
        builder.Property(p => p.UpdatedAtUtc);

        builder.HasOne<Diplome>()
            .WithMany()
            .HasForeignKey(p => p.DiplomeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.DiplomeId);
    }
}
