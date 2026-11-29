namespace JobTracker.Application.Common.Exceptions;

/// <summary>
/// Exception levée par le pipeline de validation lorsqu'une commande ou une requête est invalide
/// (traduite en HTTP 400 par l'API).
/// </summary>
/// <remarks>
/// Nommée ainsi pour éviter toute ambiguïté avec <c>FluentValidation.ValidationException</c>.
/// </remarks>
public sealed class ValidationApplicationException : Exception
{
    /// <summary>
    /// Crée l'exception à partir des erreurs regroupées par propriété.
    /// </summary>
    /// <param name="erreurs">Messages d'erreur, regroupés par nom de propriété.</param>
    public ValidationApplicationException(IReadOnlyDictionary<string, string[]> erreurs)
        : base("Une ou plusieurs erreurs de validation sont survenues.")
    {
        Erreurs = erreurs;
    }

    /// <summary>Messages d'erreur, regroupés par nom de propriété.</summary>
    public IReadOnlyDictionary<string, string[]> Erreurs { get; }
}
