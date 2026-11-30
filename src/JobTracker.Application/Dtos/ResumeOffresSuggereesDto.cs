namespace JobTracker.Application.Dtos;

/// <summary>
/// Résumé des offres suggérées (pastille de la navigation, carte du tableau de bord).
/// </summary>
/// <param name="Fournisseur">Sources configurées (« Adzuna », « Adzuna + Jooble » ou « Exemple »).</param>
/// <param name="NombreNouvelles">Nombre d'offres au statut <c>Nouvelle</c>.</param>
/// <param name="MeilleurScore">Meilleur score parmi les nouvelles offres, s'il y en a un.</param>
/// <param name="DerniereCollecteUtc">Moment de la dernière offre collectée, s'il y en a une.</param>
public sealed record ResumeOffresSuggereesDto(
    string Fournisseur,
    int NombreNouvelles,
    int? MeilleurScore,
    DateTime? DerniereCollecteUtc);
