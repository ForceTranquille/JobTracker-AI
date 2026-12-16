namespace JobTracker.Application.Dtos;

/// <summary>
/// Bilan d'une collecte d'offres suggérées.
/// </summary>
/// <param name="Fournisseur">Sources interrogées (« Adzuna », « Adzuna + Jooble » ou « Exemple »).</param>
/// <param name="Recherches">Nombre de recherches lancées (mots-clés × lieux × sources).</param>
/// <param name="Trouvees">Nombre d'offres renvoyées par la source, doublons compris.</param>
/// <param name="Nouvelles">Nombre d'offres jamais vues, enregistrées comme suggestions.</param>
/// <param name="Analysees">Nombre de nouvelles offres dont les compétences ont été extraites par l'IA.</param>
/// <param name="Erreurs">Messages (en français) des recherches ou analyses en échec ; vide si tout a réussi.</param>
/// <param name="Doublons">Nombre d'annonces écartées parce qu'une autre source avait déjà la même offre.</param>
public sealed record CollecteResultatDto(
    string Fournisseur,
    int Recherches,
    int Trouvees,
    int Nouvelles,
    int Analysees,
    IReadOnlyList<string> Erreurs,
    int Doublons = 0);
