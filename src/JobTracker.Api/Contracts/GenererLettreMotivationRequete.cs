namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps facultatif de la requête de génération d'une lettre de motivation.
/// </summary>
/// <param name="Ton">Ton souhaité (ex. « formel », « chaleureux ») ; « professionnel » par défaut.</param>
public sealed record GenererLettreMotivationRequete(string? Ton);
