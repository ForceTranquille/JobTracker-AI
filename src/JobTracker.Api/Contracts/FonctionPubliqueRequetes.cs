using JobTracker.Domain.Enums;

namespace JobTracker.Api.Contracts;

/// <summary>Fiche d'une offre de la fonction publique.</summary>
public sealed record OffrePubliqueRequete(
    string Titre,
    string Organisme,
    string CodeCorps,
    string? Lieu,
    string? NumeroOffre,
    string? Url,
    DateOnly? DebutInscription,
    DateOnly? FinInscription,
    int? AnneesExperienceExigees,
    string? Exigences);

/// <summary>Nouveau statut d'une offre de la fonction publique.</summary>
/// <param name="Statut">AEtudier, CandidatureEnvoyee ou Ecartee.</param>
/// <param name="DateCandidature">Date du dépôt ; aujourd'hui si absente.</param>
public sealed record StatutOffrePubliqueRequete(StatutOffrePublique Statut, DateOnly? DateCandidature);
