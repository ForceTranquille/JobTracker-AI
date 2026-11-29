using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="Entreprise"/> vers la table <c>Entreprises</c>.
/// </summary>
internal sealed class EntrepriseConfiguration : IEntityTypeConfiguration<Entreprise>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Entreprise> builder)
    {
        builder.ToTable("Entreprises");

        builder.HasKey(e => e.Id);
        // L'identifiant est généré par le domaine (Guid), jamais par la base.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Nom).HasMaxLength(Entreprise.LongueurMaxNom).IsRequired();
        builder.Property(e => e.Ville).HasMaxLength(Entreprise.LongueurMaxTexteCourt);
        builder.Property(e => e.Secteur).HasMaxLength(Entreprise.LongueurMaxTexteCourt);
        builder.Property(e => e.SiteWeb).HasMaxLength(Entreprise.LongueurMaxSiteWeb);

        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.UpdatedAtUtc);

        builder.HasIndex(e => e.Nom);
    }
}
