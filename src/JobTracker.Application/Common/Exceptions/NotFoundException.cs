namespace JobTracker.Application.Common.Exceptions;

/// <summary>
/// Exception levée lorsqu'une entité demandée est introuvable (traduite en HTTP 404 par l'API).
/// </summary>
public sealed class NotFoundException : Exception
{
    /// <summary>
    /// Crée l'exception pour l'entité et l'identifiant donnés.
    /// </summary>
    /// <param name="entite">Nom de l'entité recherchée (ex. « Candidature »).</param>
    /// <param name="id">Identifiant recherché.</param>
    public NotFoundException(string entite, Guid id)
        : base($"{entite} introuvable (identifiant : {id}).")
    {
        Entite = entite;
        Id = id;
    }

    /// <summary>Nom de l'entité recherchée.</summary>
    public string Entite { get; }

    /// <summary>Identifiant recherché.</summary>
    public Guid Id { get; }
}
