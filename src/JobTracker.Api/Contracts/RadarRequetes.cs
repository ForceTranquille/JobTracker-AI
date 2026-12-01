using JobTracker.Domain.Enums;

namespace JobTracker.Api.Contracts;

/// <summary>Critère de recherche du radar (tous les champs sont facultatifs).</summary>
public sealed record RechercheRadarRequete(string? Lieu, string? Pays, string? Secteur, string? CodeCnp);

/// <summary>Entreprise à garder sous le radar.</summary>
public sealed record AjouterFavoriRadarRequete(string Nom, string? Ville, string? Secteur, int? OffresActives, string? Criteres = null);

/// <summary>Fiche d'un favori du radar.</summary>
public sealed record ModifierFavoriRadarRequete(
    StatutRadar Statut,
    string? Ville,
    string? Secteur,
    string? SiteCarrieres,
    string? ContactNom,
    string? ContactPoste,
    string? ContactCourriel,
    string? ContactLinkedIn,
    string? Notes);

/// <summary>Étape à noter dans la chronologie d'un favori.</summary>
/// <param name="Etape">Nature de l'étape (« CvEnvoye », « Entretien », « Note »…).</param>
/// <param name="Description">Détail facultatif ; obligatoire pour une note.</param>
/// <param name="SurvenuLeUtc">Date de l'étape ; maintenant si absente.</param>
public sealed record NoterDemarcheRadarRequete(EtapeRadar Etape, string? Description, DateTime? SurvenuLeUtc);

/// <summary>Prochaine étape prévue d'un favori ; une action vide l'efface.</summary>
public sealed record ProchaineEtapeRadarRequete(string? Action, DateOnly? Le);

/// <summary>Noms d'entreprises pour lesquels chercher des signaux (contacts, contrats publics).</summary>
public sealed record NomsEntreprisesRequete(IReadOnlyList<string> Noms);
