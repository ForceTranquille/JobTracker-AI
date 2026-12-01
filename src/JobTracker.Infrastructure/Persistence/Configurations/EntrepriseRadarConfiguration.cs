using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="EntrepriseRadar"/> vers la table <c>EntreprisesRadar</c>.
/// </summary>
internal sealed class EntrepriseRadarConfiguration : IEntityTypeConfiguration<EntrepriseRadar>
{
    private const int LongueurMaxEnum = 30;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EntrepriseRadar> builder)
    {
        builder.ToTable("EntreprisesRadar");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Nom).HasMaxLength(EntrepriseRadar.LongueurMaxNom).IsRequired();
        builder.Property(e => e.Ville).HasMaxLength(EntrepriseRadar.LongueurMaxCourt);
        builder.Property(e => e.Secteur).HasMaxLength(EntrepriseRadar.LongueurMaxCourt);
        builder.Property(e => e.SiteCarrieres).HasMaxLength(EntrepriseRadar.LongueurMaxUrl);
        builder.Property(e => e.Statut).HasConversion<string>().HasMaxLength(LongueurMaxEnum);
        builder.Property(e => e.ContactNom).HasMaxLength(EntrepriseRadar.LongueurMaxContact);
        builder.Property(e => e.ContactPoste).HasMaxLength(EntrepriseRadar.LongueurMaxContact);
        builder.Property(e => e.ContactCourriel).HasMaxLength(EntrepriseRadar.LongueurMaxCourriel);
        builder.Property(e => e.ContactLinkedIn).HasMaxLength(EntrepriseRadar.LongueurMaxUrl);
        builder.Property(e => e.Notes).HasMaxLength(EntrepriseRadar.LongueurMaxNotes);
        builder.Property(e => e.ProchaineAction).HasMaxLength(EntrepriseRadar.LongueurMaxProchaineAction);
        builder.Property(e => e.ProchaineActionLe);
        builder.Property(e => e.OffresActives);
        builder.Property(e => e.OffresActivesPrecedentes);
        builder.Property(e => e.OffresVuesLeUtc);
        builder.Property(e => e.CriteresObservation).HasMaxLength(EntrepriseRadar.LongueurMaxCriteres);
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.UpdatedAtUtc);

        builder.Ignore(e => e.Tendance);

        builder.HasMany(e => e.Evenements)
            .WithOne()
            .HasForeignKey(ev => ev.EntrepriseRadarId)
            .OnDelete(DeleteBehavior.Cascade);

        // La propriété publique est en lecture seule : EF passe par le champ privé _evenements.
        builder.Navigation(e => e.Evenements)
            .HasField("_evenements")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
