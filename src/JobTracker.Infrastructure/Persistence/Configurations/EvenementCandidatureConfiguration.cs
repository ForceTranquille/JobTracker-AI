using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="EvenementCandidature"/> vers la table <c>EvenementsCandidature</c>.
/// La relation avec <see cref="Candidature"/> est configurée dans <see cref="CandidatureConfiguration"/>.
/// </summary>
internal sealed class EvenementCandidatureConfiguration : IEntityTypeConfiguration<EvenementCandidature>
{
    /// <summary>Longueur maximale des colonnes d'énumération stockées en texte.</summary>
    private const int LongueurMaxEnum = 30;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EvenementCandidature> builder)
    {
        builder.ToTable("EvenementsCandidature");

        builder.HasKey(e => e.Id);
        // Guid fourni par le domaine : un événement ajouté à l'historique d'une candidature suivie
        // est ainsi détecté comme « Added » (et non « Modified »).
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.AncienStatut).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(e => e.NouveauStatut).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(e => e.Commentaire).HasMaxLength(EvenementCandidature.LongueurMaxCommentaire);
        builder.Property(e => e.SurvenuLeUtc).IsRequired();
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.UpdatedAtUtc);

        builder.HasIndex(e => e.CandidatureId);
    }
}
