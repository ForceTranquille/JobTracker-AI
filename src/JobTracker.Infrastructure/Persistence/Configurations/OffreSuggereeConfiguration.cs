using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="OffreSuggeree"/> vers la table <c>OffresSuggerees</c>, avec le salaire (colonnes
/// <c>Salaire_*</c>), le score (colonnes <c>Score_*</c>, listes en JSON) et les compétences
/// (table <c>OffreSuggereeCompetences</c>).
/// </summary>
/// <remarks>
/// L'index unique (<c>Source</c>, <c>IdExterne</c>) garantit qu'une offre n'est jamais enregistrée deux fois.
/// Aucune clé étrangère vers la candidature créée : la suggestion n'en garde que l'identifiant, pour information.
/// </remarks>
internal sealed class OffreSuggereeConfiguration : IEntityTypeConfiguration<OffreSuggeree>
{
    /// <summary>Longueur maximale des colonnes d'énumération stockées en texte.</summary>
    private const int LongueurMaxEnum = 30;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OffreSuggeree> builder)
    {
        builder.ToTable("OffresSuggerees");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.Source).HasMaxLength(OffreSuggeree.LongueurMaxSource).IsRequired();
        builder.Property(o => o.IdExterne).HasMaxLength(OffreSuggeree.LongueurMaxIdExterne).IsRequired();
        builder.Property(o => o.Titre).HasMaxLength(OffreSuggeree.LongueurMaxTitre).IsRequired();
        builder.Property(o => o.NomEntreprise).HasMaxLength(OffreSuggeree.LongueurMaxNomEntreprise).IsRequired();
        builder.Property(o => o.Lieu).HasMaxLength(OffreSuggeree.LongueurMaxLieu);
        builder.Property(o => o.Url).HasMaxLength(OffreSuggeree.LongueurMaxUrl).IsRequired();
        builder.Property(o => o.Extrait).HasMaxLength(OffreSuggeree.LongueurMaxExtrait).IsRequired();
        builder.Property(o => o.DatePublication);
        builder.Property(o => o.Statut).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(o => o.CandidatureId);
        builder.Property(o => o.CollecteeLeUtc).IsRequired();
        builder.Property(o => o.Pays).HasMaxLength(OffreSuggeree.LongueurMaxPays);
        builder.Property(o => o.NomVeille).HasMaxLength(OffreSuggeree.LongueurMaxNomVeille);
        builder.Property(o => o.ModeTravail).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(o => o.CreatedAtUtc).IsRequired();
        builder.Property(o => o.UpdatedAtUtc);

        builder.HasIndex(o => new { o.Source, o.IdExterne }).IsUnique();
        builder.HasIndex(o => o.Statut);

        builder.OwnsOne(o => o.Salaire, salaire =>
        {
            salaire.Property(s => s.Minimum).HasColumnName("Salaire_Minimum").HasPrecision(18, 2);
            salaire.Property(s => s.Maximum).HasColumnName("Salaire_Maximum").HasPrecision(18, 2);
            salaire.Property(s => s.Devise).HasColumnName("Salaire_Devise").HasMaxLength(3).IsRequired();
        });

        builder.OwnsOne(o => o.Score, score =>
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

        builder.OwnsMany(o => o.Competences, competence =>
        {
            competence.ToTable("OffreSuggereeCompetences");
            competence.WithOwner().HasForeignKey("OffreSuggereeId");
            competence.Property<int>("Id");
            competence.HasKey("Id");

            competence.Property(c => c.Nom).HasMaxLength(CompetenceRequise.LongueurMaxNom).IsRequired();
            competence.Property(c => c.Importance).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
            competence.Property(c => c.AnneesMinimum);
        });

        // La propriété publique est en lecture seule : EF passe par le champ privé _competences.
        builder.Navigation(o => o.Competences)
            .HasField("_competences")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
