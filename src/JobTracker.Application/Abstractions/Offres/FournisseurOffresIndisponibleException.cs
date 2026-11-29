namespace JobTracker.Application.Abstractions.Offres;

/// <summary>
/// Exception levée par un <see cref="IFournisseurOffres"/> lorsque la source d'offres est injoignable,
/// mal configurée ou renvoie une réponse inexploitable (traduite en HTTP 503 par l'API).
/// </summary>
/// <remarks>
/// Le message est affiché au client : il doit être en français et ne jamais contenir de secret
/// (clé d'API, URL complète de la requête).
/// </remarks>
public sealed class FournisseurOffresIndisponibleException : Exception
{
    /// <summary>Crée l'exception avec un message destiné à l'utilisateur.</summary>
    public FournisseurOffresIndisponibleException(string message)
        : base(message)
    {
    }

    /// <summary>Crée l'exception avec un message destiné à l'utilisateur et la cause technique.</summary>
    public FournisseurOffresIndisponibleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
