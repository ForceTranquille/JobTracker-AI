using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>Résultat d'une recherche de postes au Canada.</summary>
/// <param name="Postes">Postes distincts, des plus récents aux plus anciens.</param>
/// <param name="MotsCles">Intitulés réellement cherchés.</param>
/// <param name="Erreurs">Sources en échec, une fois chacune : leurs résultats sont absents ou incomplets.</param>
public sealed record RecherchePostesDto(
    IReadOnlyList<PosteTrouveDto> Postes,
    IReadOnlyList<string> MotsCles,
    IReadOnlyList<string> Erreurs);

/// <summary>Un poste trouvé.</summary>
/// <param name="Cle">Clé unique dans les résultats (source et identifiant).</param>
/// <param name="Titre">Intitulé du poste.</param>
/// <param name="Entreprise">Employeur, ou null si la source ne le précise pas.</param>
/// <param name="Lieu">Lieu donné par la source.</param>
/// <param name="Province">Code de la province (ex. « QC »).</param>
/// <param name="Url">Lien vers l'annonce.</param>
/// <param name="Extrait">Extrait de la description.</param>
/// <param name="DatePublication">Date de publication, si connue.</param>
/// <param name="SalaireMin">Salaire annuel minimal, si connu.</param>
/// <param name="SalaireMax">Salaire annuel maximal, si connu.</param>
/// <param name="ModeTravail">Mode de travail déduit du texte, s'il est mentionné.</param>
/// <param name="Source">Source de l'offre, à citer à l'affichage.</param>
public sealed record PosteTrouveDto(
    string Cle,
    string Titre,
    string? Entreprise,
    string? Lieu,
    string Province,
    string Url,
    string Extrait,
    DateOnly? DatePublication,
    decimal? SalaireMin,
    decimal? SalaireMax,
    ModeTravail? ModeTravail,
    string Source);
