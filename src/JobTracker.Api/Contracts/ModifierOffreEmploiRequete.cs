using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;

namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps de la requête de modification d'une offre d'emploi (l'identifiant vient de l'adresse).
/// </summary>
/// <param name="Titre">Intitulé du poste.</param>
/// <param name="Description">Texte complet de l'annonce.</param>
/// <param name="EntrepriseId">Entreprise qui publie l'offre.</param>
/// <param name="TypeEmploi">Type de contrat.</param>
/// <param name="ModeTravail">Présentiel, hybride ou télétravail.</param>
/// <param name="Url">Lien vers l'annonce d'origine ; vide pour l'effacer.</param>
/// <param name="Localisation">Lieu de travail ; vide pour l'effacer.</param>
/// <param name="Salaire">Fourchette salariale ; <c>null</c> pour l'effacer.</param>
/// <param name="DatePublication">Date de publication ; <c>null</c> pour l'effacer.</param>
/// <param name="Competences">Remplacent les compétences de l'offre ; absentes ou <c>null</c>, elles sont gardées.</param>
public sealed record ModifierOffreEmploiRequete(
    string Titre,
    string Description,
    Guid EntrepriseId,
    TypeEmploi TypeEmploi = TypeEmploi.TempsPlein,
    ModeTravail ModeTravail = ModeTravail.Presentiel,
    string? Url = null,
    string? Localisation = null,
    SalaireDto? Salaire = null,
    DateOnly? DatePublication = null,
    IReadOnlyList<CompetenceRequiseDto>? Competences = null);
