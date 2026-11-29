namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps de la requête de modification des notes d'une candidature.
/// </summary>
/// <param name="Notes">Nouvelles notes ; vide ou <c>null</c> pour les effacer.</param>
public sealed record ModifierNotesRequete(string? Notes);
