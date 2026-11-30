using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="Candidature"/> vers la table <c>Candidatures</c>, avec le score de correspondance
/// (colonnes <c>Score_*</c>) et l'historique (table <c>EvenementsCandidature</c>).
/// </summary>
internal sealed class CandidatureConfiguration : IEntityTypeConfiguration<Candidature>
{
    /// <summary>Longueur maximale des colonnes d'énumération stockées en texte.</summary>
    private const int LongueurMaxEnum = 30;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Candidature> builder)
    {
        builder.ToTable("Candidatures");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Statut).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(c => c.DateCandidature);
        builder.Property(c => c.DateRelance);
        builder.Property(c => c.Notes);
        builder.Property(c => c.LettreMotivation);
        builder.Property(c => c.CvAdapte);
        builder.Property(c => c.CreatedAtUtc).IsRequired();
        builder.Property(c => c.UpdatedAtUtc);

        // Propriété calculée à partir du statut : pas de colonne.
        builder.Ignore(c => c.EstTerminee);

        builder.HasOne<OffreEmploi>()
            .WithMany()
            .HasForeignKey(c => c.OffreEmploiId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Statut);
        builder.HasIndex(c => c.DateRelance);

        // Score facultatif stocké dans la table de la candidature ; les listes sont sérialisées en JSON.
        builder.OwnsOne(c => c.Score, score =>
        {
            score.Property(s => s.Valeur).HasColumnName("Score_Valeur");
            score.Property(s => s.CalculeLeUtc).HasColumnName("Score_CalculeLeUtc");
            score.Property(s => s.PointsForts)
                .HasColumnName("Score_PointsForts")
                .HasConversion(ConversionListeTexteJson.Convertisseur, ConversionListeTexteJson.Comparateur);
            score.Property(s => s.Manques)
                .HasColumnName("Score_Manques")
                .HasConversion(ConversionListeTexteJson.Convertisseur, ConversionListeTexteJson.Comparateur);
        });

        builder.HasMany(c => c.Historique)
            .WithOne()
            .HasForeignKey(e => e.CandidatureId)
            .OnDelete(DeleteBehavior.Cascade);

        // La propriété publique est en lecture seule : EF passe par le champ privé _historique.
        builder.Navigation(c => c.Historique)
            .HasField("_historique")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
