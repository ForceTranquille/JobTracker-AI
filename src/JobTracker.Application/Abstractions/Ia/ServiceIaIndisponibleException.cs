namespace JobTracker.Application.Abstractions.Ia;

/// <summary>
/// Exception levée par l'implémentation de <see cref="IServiceIa"/> lorsque le service d'IA est injoignable,
/// mal configuré ou renvoie une réponse inexploitable (traduite en HTTP 503 par l'API).
/// </summary>
/// <remarks>
/// Le message est affiché au client : il doit être en français et ne jamais contenir de secret (clé d'API).
/// </remarks>
public sealed class ServiceIaIndisponibleException : Exception
{
    /// <summary>Crée l'exception avec un message destiné à l'utilisateur.</summary>
    public ServiceIaIndisponibleException(string message)
        : base(message)
    {
    }

    /// <summary>Crée l'exception avec un message destiné à l'utilisateur et la cause technique.</summary>
    public ServiceIaIndisponibleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
