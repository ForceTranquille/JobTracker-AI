namespace JobTracker.Application.Dtos;

/// <summary>
/// Résultat de l'ajout d'une offre suggérée aux candidatures.
/// </summary>
/// <param name="CandidatureId">Candidature créée (statut <c>Brouillon</c>).</param>
/// <param name="OffreEmploiId">Offre d'emploi créée à partir de la suggestion.</param>
public sealed record OffreSuggereeAjouteeDto(Guid CandidatureId, Guid OffreEmploiId);
