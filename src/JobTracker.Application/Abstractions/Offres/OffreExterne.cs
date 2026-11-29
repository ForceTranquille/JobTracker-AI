namespace JobTracker.Application.Abstractions.Offres;

/// <summary>
/// Offre d'emploi telle que renvoyée par une source externe, avant validation par le domaine.
/// </summary>
/// <param name="IdExterne">Identifiant de l'offre chez la source.</param>
/// <param name="Titre">Intitulé du poste (texte brut, sans HTML).</param>
/// <param name="NomEntreprise">Nom de l'employeur.</param>
/// <param name="Lieu">Lieu de travail, s'il est connu.</param>
/// <param name="Url">Lien vers l'offre d'origine.</param>
/// <param name="Extrait">Extrait de la description (texte brut, sans HTML).</param>
/// <param name="DatePublication">Date de publication, si connue.</param>
/// <param name="SalaireMin">Salaire annuel minimal annoncé, s'il est connu.</param>
/// <param name="SalaireMax">Salaire annuel maximal annoncé, s'il est connu.</param>
public sealed record OffreExterne(
    string IdExterne,
    string Titre,
    string NomEntreprise,
    string? Lieu,
    string Url,
    string Extrait,
    DateOnly? DatePublication = null,
    decimal? SalaireMin = null,
    decimal? SalaireMax = null);
