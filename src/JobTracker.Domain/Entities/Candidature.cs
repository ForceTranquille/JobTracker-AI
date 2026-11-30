using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Candidature à une offre d'emploi : racine d'agrégat qui garantit les règles du cycle de vie
/// (transitions de statut, relances, historique).
/// </summary>
/// <remarks>
/// Les méthodes qui dépendent de la date du jour reçoivent <c>aujourdhui</c> en paramètre au lieu de lire
/// l'horloge système. Le domaine reste ainsi déterministe et testable : les tests fixent la date, et la couche
/// Application la fournit (par exemple via <c>TimeProvider</c>) en tenant compte du fuseau horaire de l'utilisateur.
/// </remarks>
public sealed class Candidature : BaseEntity
{
    /// <summary>Statuts finaux : aucune transition n'est possible depuis ces statuts.</summary>
    private static readonly StatutCandidature[] _statutsTerminaux =
        [StatutCandidature.Acceptee, StatutCandidature.Refusee, StatutCandidature.Abandonnee];

    /// <summary>Transitions de statut autorisées (statut actuel → statuts possibles).</summary>
    private static readonly Dictionary<StatutCandidature, StatutCandidature[]> _transitionsAutorisees = new()
    {
        [StatutCandidature.Brouillon] = [StatutCandidature.Postulee, StatutCandidature.Abandonnee],
        [StatutCandidature.Postulee] =
            [StatutCandidature.Entrevue, StatutCandidature.Offre, StatutCandidature.Refusee, StatutCandidature.Abandonnee],
        [StatutCandidature.Entrevue] =
            [StatutCandidature.Entrevue, StatutCandidature.Offre, StatutCandidature.Refusee, StatutCandidature.Abandonnee],
        [StatutCandidature.Offre] =
            [StatutCandidature.Acceptee, StatutCandidature.Refusee, StatutCandidature.Abandonnee],
        [StatutCandidature.Acceptee] = [],
        [StatutCandidature.Refusee] = [],
        [StatutCandidature.Abandonnee] = [],
    };

    private readonly List<EvenementCandidature> _historique = [];

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Candidature()
    {
    }

    /// <summary>Identifiant de l'offre d'emploi visée.</summary>
    public Guid OffreEmploiId { get; private set; }

    /// <summary>Statut actuel de la candidature.</summary>
    public StatutCandidature Statut { get; private set; }

    /// <summary>Date d'envoi de la candidature (renseignée au passage à <see cref="StatutCandidature.Postulee"/>).</summary>
    public DateOnly? DateCandidature { get; private set; }

    /// <summary>Dernier score de correspondance calculé, s'il existe.</summary>
    public ScoreCorrespondance? Score { get; private set; }

    /// <summary>Notes personnelles libres.</summary>
    public string? Notes { get; private set; }

    /// <summary>Lettre de motivation associée, si elle a été rédigée.</summary>
    public string? LettreMotivation { get; private set; }

    /// <summary>CV adapté à l'offre (texte structuré : titres « ## », puces « - »), s'il a été généré.</summary>
    public string? CvAdapte { get; private set; }

    /// <summary>Date de relance planifiée, s'il y en a une.</summary>
    public DateOnly? DateRelance { get; private set; }

    /// <summary>Historique chronologique des changements de statut, création incluse.</summary>
    public IReadOnlyCollection<EvenementCandidature> Historique => _historique.AsReadOnly();

    /// <summary>Indique si la candidature est dans un statut final (acceptée, refusée ou abandonnée).</summary>
    public bool EstTerminee => Array.IndexOf(_statutsTerminaux, Statut) >= 0;

    /// <summary>
    /// Crée une candidature au statut <see cref="StatutCandidature.Brouillon"/> et enregistre l'événement de création.
    /// </summary>
    /// <exception cref="DomainException">Si l'identifiant de l'offre est vide.</exception>
    public static Candidature Creer(Guid offreEmploiId)
    {
        var candidature = new Candidature
        {
            OffreEmploiId = Guard.AgainstEmpty(offreEmploiId, nameof(OffreEmploiId)),
            Statut = StatutCandidature.Brouillon,
        };

        candidature.AjouterEvenement(null, StatutCandidature.Brouillon, null);
        return candidature;
    }

    /// <summary>
    /// Indique si la transition du statut actuel vers <paramref name="nouveau"/> est autorisée.
    /// </summary>
    public bool PeutPasserA(StatutCandidature nouveau) =>
        _transitionsAutorisees.TryGetValue(Statut, out var possibles) && Array.IndexOf(possibles, nouveau) >= 0;

    /// <summary>
    /// Fait évoluer le statut de la candidature selon les transitions autorisées.
    /// </summary>
    /// <param name="nouveau">Statut visé.</param>
    /// <param name="aujourdhui">Date du jour, fournie par l'appelant (voir la remarque de la classe).</param>
    /// <param name="commentaire">Commentaire facultatif conservé dans l'historique.</param>
    /// <remarks>
    /// Le passage à <see cref="StatutCandidature.Postulee"/> fixe <see cref="DateCandidature"/> ;
    /// le passage à un statut final annule la relance planifiée.
    /// </remarks>
    /// <exception cref="DomainException">Si la transition n'est pas autorisée.</exception>
    public void ChangerStatut(StatutCandidature nouveau, DateOnly aujourdhui, string? commentaire = null)
    {
        if (!PeutPasserA(nouveau))
        {
            throw new DomainException($"Transition de statut invalide : {Statut} → {nouveau}.");
        }

        var ancien = Statut;
        Statut = nouveau;

        if (nouveau == StatutCandidature.Postulee)
        {
            DateCandidature = aujourdhui;
        }

        if (EstTerminee)
        {
            DateRelance = null;
        }

        AjouterEvenement(ancien, nouveau, commentaire);
        MarquerModifie();
    }

    /// <summary>
    /// Enregistre (ou remplace) le score de correspondance.
    /// </summary>
    public void EnregistrerScore(ScoreCorrespondance score)
    {
        ArgumentNullException.ThrowIfNull(score);
        Score = score;
        MarquerModifie();
    }

    /// <summary>
    /// Planifie une relance auprès de l'employeur.
    /// </summary>
    /// <param name="date">Date de la relance ; doit être postérieure à <paramref name="aujourdhui"/>.</param>
    /// <param name="aujourdhui">Date du jour, fournie par l'appelant (voir la remarque de la classe).</param>
    /// <exception cref="DomainException">
    /// Si la candidature est encore un brouillon ou est terminée, ou si la date n'est pas dans le futur.
    /// </exception>
    public void PlanifierRelance(DateOnly date, DateOnly aujourdhui)
    {
        if (Statut == StatutCandidature.Brouillon)
        {
            throw new DomainException("Impossible de planifier une relance pour une candidature au brouillon.");
        }

        if (EstTerminee)
        {
            throw new DomainException("Impossible de planifier une relance pour une candidature terminée.");
        }

        if (date <= aujourdhui)
        {
            throw new DomainException("La date de relance doit être postérieure à la date du jour.");
        }

        DateRelance = date;
        MarquerModifie();
    }

    /// <summary>
    /// Annule la relance planifiée, s'il y en a une.
    /// </summary>
    public void AnnulerRelance()
    {
        if (DateRelance is null)
        {
            return;
        }

        DateRelance = null;
        MarquerModifie();
    }

    /// <summary>
    /// Indique si une relance est arrivée à échéance à la date donnée.
    /// </summary>
    /// <param name="aujourdhui">Date du jour, fournie par l'appelant (voir la remarque de la classe).</param>
    public bool RelanceEstDue(DateOnly aujourdhui) =>
        DateRelance.HasValue && DateRelance.Value <= aujourdhui && !EstTerminee;

    /// <summary>
    /// Remplace les notes personnelles ; une valeur vide les efface.
    /// </summary>
    public void ModifierNotes(string? notes)
    {
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        MarquerModifie();
    }

    /// <summary>
    /// Définit la lettre de motivation de la candidature.
    /// </summary>
    /// <exception cref="DomainException">Si la lettre est vide.</exception>
    public void DefinirLettreMotivation(string lettreMotivation)
    {
        LettreMotivation = Guard.AgainstNullOrWhiteSpace(lettreMotivation, nameof(LettreMotivation));
        MarquerModifie();
    }

    /// <summary>
    /// Enregistre (ou remplace) le CV adapté à l'offre de la candidature.
    /// </summary>
    /// <exception cref="DomainException">Si le CV est vide.</exception>
    public void DefinirCvAdapte(string cvAdapte)
    {
        CvAdapte = Guard.AgainstNullOrWhiteSpace(cvAdapte, nameof(CvAdapte));
        MarquerModifie();
    }

    private void AjouterEvenement(StatutCandidature? ancien, StatutCandidature nouveau, string? commentaire) =>
        _historique.Add(EvenementCandidature.Creer(Id, ancien, nouveau, commentaire, DateTime.UtcNow));
}
