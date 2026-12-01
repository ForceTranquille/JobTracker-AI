using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobTracker.Infrastructure.Persistence.Repositories;

/// <summary>Implémentation EF Core de <see cref="IContactLinkedInRepository"/>.</summary>
/// <param name="context">Contexte de la requête courante.</param>
public sealed class ContactLinkedInRepository(JobTrackerDbContext context) : IContactLinkedInRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactLinkedIn>> ListerAsync(CancellationToken cancellationToken = default) =>
        await context.ContactsLinkedIn.AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(int Nombre, DateTime? ImporteLeUtc)> ResumerAsync(CancellationToken cancellationToken = default)
    {
        var nombre = await context.ContactsLinkedIn.CountAsync(cancellationToken);
        var date = nombre == 0
            ? null
            : await context.ContactsLinkedIn.MaxAsync(c => (DateTime?)c.CreatedAtUtc, cancellationToken);
        return (nombre, date);
    }

    /// <inheritdoc />
    /// <remarks>Les anciennes relations sont chargées puis marquées supprimées : tout part dans la même transaction.</remarks>
    public async Task RemplacerToutesAsync(IReadOnlyList<ContactLinkedIn> contacts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        var anciens = await context.ContactsLinkedIn.ToListAsync(cancellationToken);
        context.ContactsLinkedIn.RemoveRange(anciens);
        context.ContactsLinkedIn.AddRange(contacts);
    }
}
