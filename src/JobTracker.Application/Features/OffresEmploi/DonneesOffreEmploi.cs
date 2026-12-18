using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Features.OffresEmploi;

/// <summary>
/// Champs d'une offre saisis par l'utilisateur, communs à la création et à la modification : une seule source
/// pour les règles de validation.
/// </summary>
public interface IDonneesOffreEmploi
{
    /// <summary>Intitulé du poste.</summary>
    string Titre { get; }

    /// <summary>Texte complet de l'annonce.</summary>
    string Description { get; }

    /// <summary>Entreprise qui publie l'offre.</summary>
    Guid EntrepriseId { get; }

    /// <summary>Type de contrat.</summary>
    TypeEmploi TypeEmploi { get; }

    /// <summary>Mode de travail.</summary>
    ModeTravail ModeTravail { get; }

    /// <summary>Lien vers l'annonce d'origine.</summary>
    string? Url { get; }

    /// <summary>Lieu de travail.</summary>
    string? Localisation { get; }

    /// <summary>Fourchette salariale.</summary>
    SalaireDto? Salaire { get; }

    /// <summary>Compétences demandées.</summary>
    IReadOnlyList<CompetenceRequiseDto>? Competences { get; }
}
