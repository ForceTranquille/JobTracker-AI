namespace JobTracker.Api.Contracts;

/// <summary>
/// Lettre de motivation générée (et enregistrée sur la candidature).
/// </summary>
/// <param name="Lettre">Texte de la lettre.</param>
public sealed record LettreMotivationReponse(string Lettre);
