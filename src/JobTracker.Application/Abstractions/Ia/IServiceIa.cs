namespace JobTracker.Application.Abstractions.Ia;

/// <summary>
/// Service d'intelligence artificielle utilisé par les cas d'utilisation (extraction de compétences,
/// génération de texte). L'implémentation concrète (Claude ou factice) est fournie par l'Infrastructure.
/// </summary>
public interface IServiceIa
{
    /// <summary>
    /// Extrait les compétences mentionnées dans un texte (description d'offre, CV, etc.).
    /// </summary>
    /// <param name="texte">Texte à analyser.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Les compétences détectées (liste vide si aucune).</returns>
    Task<IReadOnlyList<CompetenceExtraite>> ExtraireCompetencesAsync(
        string texte,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Génère un texte libre à partir d'une instruction système et d'une demande.
    /// </summary>
    /// <param name="instructionSysteme">Consigne générale donnée au modèle (rôle, ton, format).</param>
    /// <param name="demande">Demande précise de l'utilisateur.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Le texte généré.</returns>
    Task<string> GenererTexteAsync(
        string instructionSysteme,
        string demande,
        CancellationToken cancellationToken = default);
}
