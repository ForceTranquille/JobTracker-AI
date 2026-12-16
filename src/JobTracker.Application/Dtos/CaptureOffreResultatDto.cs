namespace JobTracker.Application.Dtos;

/// <summary>
/// Résultat d'une capture d'offre par l'extension de navigateur.
/// </summary>
/// <param name="Offre">Offre suggérée enregistrée (ou celle déjà capturée à la même adresse).</param>
/// <param name="DejaCapturee">Vrai si l'offre existait déjà : rien n'a été ajouté.</param>
/// <param name="Avertissement">Raison pour laquelle le score manque (IA indisponible, profil absent…), sinon <c>null</c>.</param>
public sealed record CaptureOffreResultatDto(OffreSuggereeDto Offre, bool DejaCapturee, string? Avertissement = null);
