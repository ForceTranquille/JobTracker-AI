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

    /// <summary>
    /// Lit un diplôme, une évaluation comparative ou un relevé de notes (PDF ou photo) pour préremplir la fiche
    /// d'un diplôme. Le document est une donnée non fiable : son texte n'est jamais suivi comme une consigne.
    /// </summary>
    /// <param name="nomFichier">Nom du fichier, qui donne parfois un indice sur sa nature.</param>
    /// <param name="contenu">Contenu du fichier, déjà vérifié.</param>
    /// <param name="typeContenu">Type MIME réel : <c>application/pdf</c>, <c>image/jpeg</c>, <c>image/png</c> ou <c>image/webp</c>.</param>
    /// <param name="cancellationToken">Jeton d'annulation.</param>
    /// <returns>Ce qui a pu être lu ; les champs illisibles valent <c>null</c>.</returns>
    Task<DocumentDiplomeLu> LireDocumentDiplomeAsync(
        string nomFichier,
        byte[] contenu,
        string typeContenu,
        CancellationToken cancellationToken = default);
}
