namespace JobTracker.Domain.Common;

/// <summary>
/// Classe de base pour toutes les entités du domaine.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();

    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; protected set; }

    /// <summary>
    /// Met à jour la date de dernière modification (UTC). À appeler par toute méthode qui modifie l'état.
    /// </summary>
    protected void MarquerModifie() => UpdatedAtUtc = DateTime.UtcNow;
}
