namespace JobTracker.Application.Abstractions.ContratsPublics;

/// <summary>
/// Source des contrats publics octroyés récemment (au Québec : données ouvertes du SEAO). L'implémentation est
/// fournie par l'Infrastructure ; elle garde les données en mémoire quelques heures.
/// </summary>
public interface IServiceContratsPublics
{
    /// <summary>Contrats octroyés récemment, ou une erreur explicite si la source est indisponible.</summary>
    Task<ContratsPublicsRecents> ObtenirAsync(CancellationToken cancellationToken = default);
}

/// <summary>Contrats publics récents et état de la source.</summary>
/// <param name="Contrats">Contrats connus (liste vide si la source est indisponible ou désactivée).</param>
/// <param name="Source">Description de la source (ex. « SEAO, fichier hebdomadaire du 23 novembre 2026 »).</param>
/// <param name="Erreur">Message à afficher si la source n'a pas pu être lue ; sinon <c>null</c>.</param>
/// <param name="Desactive">Vrai si le signal est désactivé par la configuration (aucun message à afficher).</param>
public sealed record ContratsPublicsRecents(
    IReadOnlyList<ContratPublic> Contrats,
    string? Source,
    string? Erreur,
    bool Desactive = false);

/// <summary>Contrat public octroyé.</summary>
/// <param name="Fournisseur">Entreprise qui a obtenu le contrat.</param>
/// <param name="Acheteur">Organisme public acheteur.</param>
/// <param name="Titre">Objet du contrat.</param>
/// <param name="Montant">Montant, s'il est publié.</param>
/// <param name="Date">Date d'octroi, si elle est publiée.</param>
public sealed record ContratPublic(string Fournisseur, string? Acheteur, string? Titre, decimal? Montant, DateOnly? Date);
