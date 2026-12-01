using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mappage de <see cref="ContactLinkedIn"/> vers la table <c>ContactsLinkedIn</c>.
/// </summary>
internal sealed class ContactLinkedInConfiguration : IEntityTypeConfiguration<ContactLinkedIn>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContactLinkedIn> builder)
    {
        builder.ToTable("ContactsLinkedIn");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Prenom).HasMaxLength(ContactLinkedIn.LongueurMaxNom).IsRequired();
        builder.Property(c => c.Nom).HasMaxLength(ContactLinkedIn.LongueurMaxNom);
        builder.Property(c => c.Entreprise).HasMaxLength(ContactLinkedIn.LongueurMaxTexte);
        builder.Property(c => c.Poste).HasMaxLength(ContactLinkedIn.LongueurMaxTexte);
        builder.Property(c => c.Url).HasMaxLength(ContactLinkedIn.LongueurMaxUrl);
        builder.Property(c => c.ConnecteLe);
        builder.Property(c => c.CreatedAtUtc).IsRequired();
        builder.Property(c => c.UpdatedAtUtc);

        builder.Ignore(c => c.NomComplet);
    }
}
