namespace JobTracker.Application.Abstractions.Offres;

/// <summary>
/// Source d'offres d'emploi externe (API officielle d'offres, ou offres d'exemple hors ligne).
/// L'implémentation est fournie par l'Infrastructure.
/// </summary>
public interface IFournisseurOffres
{
    /// <summary>Nom de la source, enregistré avec chaque offre (ex. « Adzuna », « Exemple »).</summary>
    string Nom { get; }

    /// <summary>
    /// Indique si la source sait chercher dans ce pays (code ISO en minuscules, ex. « ca », « ma »).
    /// Par défaut : oui.
    /// </summary>
    bool PrendEnCharge(string pays) => true;

    /// <summary>
    /// Recherche les offres correspondant au critère.
    /// </summary>
    /// <param name="critere">Mots-clés, lieu, ancienneté maximale et nombre maximal de résultats.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Les offres trouvées (liste vide si aucune).</returns>
    /// <exception cref="FournisseurOffresIndisponibleException">
    /// Si la source est injoignable, mal configurée ou renvoie une réponse inexploitable.
    /// </exception>
    Task<IReadOnlyList<OffreExterne>> RechercherAsync(
        CritereRecherche critere,
        CancellationToken cancellationToken = default);
}
