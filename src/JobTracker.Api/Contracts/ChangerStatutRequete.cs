using System.ComponentModel.DataAnnotations;
using JobTracker.Domain.Enums;

namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps de la requête de changement de statut d'une candidature.
/// </summary>
/// <param name="NouveauStatut">Statut visé (ex. « Postulee »), obligatoire.</param>
/// <param name="Commentaire">Commentaire facultatif conservé dans l'historique.</param>
public sealed record ChangerStatutRequete(
    [Required(ErrorMessage = "Le nouveau statut est obligatoire.")] StatutCandidature? NouveauStatut,
    string? Commentaire = null);
