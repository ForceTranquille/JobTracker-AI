using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="EntrepriseSuivie"/> vers la table <c>EntreprisesSuivies</c>.
/// </summary>
internal sealed class EntrepriseSuivieConfiguration : IEntityTypeConfiguration<EntrepriseSuivie>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EntrepriseSuivie> builder)
    {
        builder.ToTable("EntreprisesSuivies");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Nom).HasMaxLength(EntrepriseSuivie.LongueurMaxNom).IsRequired();
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.UpdatedAtUtc);
    }
}
