namespace JobTracker.Application.Dtos;

/// <summary>
/// Résultat d'une alerte d'essai.
/// </summary>
/// <param name="Canaux">Canaux configurés auxquels l'essai a été envoyé (« Courriel », « ntfy »).</param>
/// <param name="Erreurs">Un message par canal en échec ; vide si tout a été envoyé.</param>
public sealed record TestAlertesDto(IReadOnlyList<string> Canaux, IReadOnlyList<string> Erreurs);
