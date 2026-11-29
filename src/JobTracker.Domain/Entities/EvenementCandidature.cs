using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Entrée de l'historique d'une candidature : un changement de statut horodaté.
/// Créé uniquement par l'agrégat <see cref="Candidature"/>.
/// </summary>
public sealed class EvenementCandidature : BaseEntity
{
    /// <summary>Longueur maximale du commentaire.</summary>
    public const int LongueurMaxCommentaire = 1000;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private EvenementCandidature()
    {
    }

    /// <summary>Identifiant de la candidature concernée.</summary>
    public Guid CandidatureId { get; private set; }

    /// <summary>Statut avant le changement ; <c>null</c> pour l'événement de création.</summary>
    public StatutCandidature? AncienStatut { get; private set; }

    /// <summary>Statut après le changement.</summary>
    public StatutCandidature NouveauStatut { get; private set; }

    /// <summary>Commentaire libre sur le changement, s'il y en a un.</summary>
    public string? Commentaire { get; private set; }

    /// <summary>Moment (UTC) du changement.</summary>
    public DateTime SurvenuLeUtc { get; private set; }

    /// <summary>
    /// Crée un événement d'historique. Réservé à <see cref="Candidature"/>.
    /// </summary>
    internal static EvenementCandidature Creer(
        Guid candidatureId,
        StatutCandidature? ancienStatut,
        StatutCandidature nouveauStatut,
        string? commentaire,
        DateTime survenuLeUtc) =>
        new()
        {
            CandidatureId = candidatureId,
            AncienStatut = ancienStatut,
            NouveauStatut = nouveauStatut,
            Commentaire = Guard.Optionnel(commentaire, nameof(Commentaire), LongueurMaxCommentaire),
            SurvenuLeUtc = survenuLeUtc,
        };
}
