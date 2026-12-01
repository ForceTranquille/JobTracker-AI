using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Dépôt des relations LinkedIn en mémoire.</summary>
public sealed class FakeContactLinkedInRepository : IContactLinkedInRepository
{
    /// <summary>Relations conservées en mémoire.</summary>
    public List<ContactLinkedIn> Contacts { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<ContactLinkedIn>> ListerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ContactLinkedIn>>(Contacts.ToList());

    /// <inheritdoc />
    public Task<(int Nombre, DateTime? ImporteLeUtc)> ResumerAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult((Contacts.Count, Contacts.Count == 0 ? (DateTime?)null : Contacts.Max(c => c.CreatedAtUtc)));

    /// <inheritdoc />
    public Task RemplacerToutesAsync(IReadOnlyList<ContactLinkedIn> contacts, CancellationToken cancellationToken = default)
    {
        Contacts.Clear();
        Contacts.AddRange(contacts);
        return Task.CompletedTask;
    }
}
