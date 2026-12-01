using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="EvenementRadar"/> vers la table <c>EvenementsRadar</c>.
/// </summary>
internal sealed class EvenementRadarConfiguration : IEntityTypeConfiguration<EvenementRadar>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EvenementRadar> builder)
    {
        builder.ToTable("EvenementsRadar");

        builder.HasKey(e => e.Id);
        // Guid fourni par le domaine : un événement ajouté à un favori suivi est détecté comme « Added ».
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Etape).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(EvenementRadar.LongueurMaxDescription);
        builder.Property(e => e.Automatique).IsRequired();
        builder.Property(e => e.SurvenuLeUtc).IsRequired();
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.UpdatedAtUtc);

        builder.HasIndex(e => e.EntrepriseRadarId);
    }
}
