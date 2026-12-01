using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>Résultat d'une recherche du radar d'embauche.</summary>
/// <param name="Entreprises">Entreprises qui recrutent, par nombre d'offres décroissant.</param>
/// <param name="MotsCles">Intitulés réellement cherchés (déduits du code CNP et du secteur).</param>
/// <param name="NombreOffres">Nombre d'offres distinctes analysées.</param>
/// <param name="Erreurs">Sources en échec (injoignable, quota atteint…), une fois chacune.</param>
/// <param name="Criteres">Clé des critères de la recherche, à renvoyer à l'ajout d'un favori (tendance comparable).</param>
/// <param name="AucuneSource">Vrai si aucune source d'offres ne couvre le pays : rien n'a pu être cherché.</param>
public sealed record RechercheRadarDto(
    IReadOnlyList<ResultatRadarDto> Entreprises,
    IReadOnlyList<string> MotsCles,
    int NombreOffres,
    IReadOnlyList<string> Erreurs,
    string Criteres,
    bool AucuneSource = false);

/// <summary>Une entreprise trouvée par le radar.</summary>
/// <param name="Nom">Nom de l'employeur.</param>
/// <param name="NombreOffres">Offres actives trouvées pour cette recherche.</param>
/// <param name="Postes">Jusqu'à trois intitulés de poste ouverts.</param>
/// <param name="Lieux">Jusqu'à trois lieux de travail.</param>
/// <param name="Sources">Sources des offres (Adzuna, Jooble…).</param>
/// <param name="DerniereOffre">Date de l'offre la plus récente, si connue.</param>
/// <param name="UrlOffre">Lien vers l'offre la plus récente.</param>
/// <param name="FavoriId">Identifiant du favori correspondant, si l'entreprise est déjà sous le radar.</param>
/// <param name="Statut">Statut du favori, s'il existe.</param>
/// <param name="Tendance">Écart d'offres actives avec l'observation précédente du favori, s'il est connu.</param>
public sealed record ResultatRadarDto(
    string Nom,
    int NombreOffres,
    IReadOnlyList<string> Postes,
    IReadOnlyList<string> Lieux,
    IReadOnlyList<string> Sources,
    DateOnly? DerniereOffre,
    string? UrlOffre,
    Guid? FavoriId,
    StatutRadar? Statut,
    int? Tendance);

/// <summary>Code CNP proposé dans la recherche du radar.</summary>
public sealed record CodeCnpDto(string Code, string Titre);
