namespace JobTracker.Domain.Common;

/// <summary>
/// Classe de base pour toutes les entités du domaine.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Identifiant généré par le domaine dès la création, sans attendre la base de données.
    /// </summary>
    public Guid Id { get; protected set; } = Guid.NewGuid();

    /// <summary>
    /// Moment de la création, en UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;

    /// <summary>
    /// Moment de la dernière modification, en UTC ; <c>null</c> tant que l'entité n'a jamais changé.
    /// </summary>
    public DateTime? UpdatedAtUtc { get; protected set; }

    /// <summary>
    /// Met à jour la date de dernière modification (UTC). À appeler par toute méthode qui modifie l'état.
    /// </summary>
    protected void MarquerModifie() => UpdatedAtUtc = DateTime.UtcNow;
}
