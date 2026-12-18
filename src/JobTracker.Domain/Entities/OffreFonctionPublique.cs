using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Offre d'emploi de la fonction publique du Québec, notée par l'utilisateur ou importée d'une alerte courriel.
/// L'admissibilité et la priorité sont calculées à la lecture, d'après les diplômes du moment.
/// </summary>
public sealed class OffreFonctionPublique : BaseEntity
{
    /// <summary>Longueur maximale du titre et de l'organisme.</summary>
    public const int LongueurMaxTexte = 200;

    /// <summary>Longueur maximale du lieu et du numéro de l'offre.</summary>
    public const int LongueurMaxCourt = 100;

    /// <summary>Longueur maximale de l'adresse de l'offre.</summary>
    public const int LongueurMaxUrl = 2000;

    /// <summary>Longueur maximale du texte des exigences.</summary>
    public const int LongueurMaxExigences = 20_000;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private OffreFonctionPublique()
    {
    }

    /// <summary>Titre de l'emploi (ex. « Technicienne ou technicien en informatique »).</summary>
    public string Titre { get; private set; } = null!;

    /// <summary>Ministère ou organisme qui recrute (ex. « Revenu Québec »).</summary>
    public string Organisme { get; private set; } = null!;

    /// <summary>Code du corps d'emploi (voir <see cref="CorpsEmploiPublics"/>).</summary>
    public string CodeCorps { get; private set; } = null!;

    /// <summary>Lieu de travail, s'il est connu.</summary>
    public string? Lieu { get; private set; }

    /// <summary>Numéro de l'offre sur la plateforme, s'il est connu (sert à reconnaître une offre déjà importée).</summary>
    public string? NumeroOffre { get; private set; }

    /// <summary>Adresse de l'offre sur la plateforme d'emplois.</summary>
    public string? Url { get; private set; }

    /// <summary>Premier jour de la période d'inscription.</summary>
    public DateOnly? DebutInscription { get; private set; }

    /// <summary>Dernier jour pour postuler ; null pour une offre sans date limite (candidature spontanée).</summary>
    public DateOnly? FinInscription { get; private set; }

    /// <summary>Années d'expérience pertinente exigées, si l'offre le précise.</summary>
    public int? AnneesExperienceExigees { get; private set; }

    /// <summary>Exigences recopiées de l'offre (scolarité, expérience, atouts).</summary>
    public string? Exigences { get; private set; }

    /// <summary>Où en est l'utilisateur avec cette offre.</summary>
    public StatutOffrePublique Statut { get; private set; }

    /// <summary>Comment l'offre est arrivée.</summary>
    public SourceOffrePublique Source { get; private set; }

    /// <summary>Date du dépôt de la candidature, si elle est envoyée.</summary>
    public DateOnly? DateCandidature { get; private set; }

    /// <summary>Corps d'emploi de l'offre (le corps « autre » si le code n'est plus connu).</summary>
    public CorpsEmploiPublic Corps =>
        CorpsEmploiPublics.Trouver(CodeCorps) ?? CorpsEmploiPublics.Trouver(CorpsEmploiPublics.CodeAutre)!;

    /// <summary>Crée une offre validée.</summary>
    /// <exception cref="DomainException">Si un champ est vide, trop long, ou si les dates sont incohérentes.</exception>
    public static OffreFonctionPublique Creer(
        string titre,
        string organisme,
        string codeCorps,
        string? lieu,
        string? numeroOffre,
        string? url,
        DateOnly? debutInscription,
        DateOnly? finInscription,
        int? anneesExperienceExigees,
        string? exigences,
        SourceOffrePublique source = SourceOffrePublique.Manuelle)
    {
        var offre = new OffreFonctionPublique { Statut = StatutOffrePublique.AEtudier, Source = source };
        offre.Appliquer(titre, organisme, codeCorps, lieu, numeroOffre, url, debutInscription, finInscription, anneesExperienceExigees, exigences);
        return offre;
    }

    /// <summary>Remplace les informations de l'offre (mêmes règles qu'à la création) ; le statut ne change pas.</summary>
    /// <exception cref="DomainException">Si une valeur n'est pas valide ; l'offre reste alors inchangée.</exception>
    public void Modifier(
        string titre,
        string organisme,
        string codeCorps,
        string? lieu,
        string? numeroOffre,
        string? url,
        DateOnly? debutInscription,
        DateOnly? finInscription,
        int? anneesExperienceExigees,
        string? exigences)
    {
        Appliquer(titre, organisme, codeCorps, lieu, numeroOffre, url, debutInscription, finInscription, anneesExperienceExigees, exigences);
        MarquerModifie();
    }

    /// <summary>Note que la candidature a été déposée ce jour-là.</summary>
    public void MarquerCandidatureEnvoyee(DateOnly le)
    {
        Statut = StatutOffrePublique.CandidatureEnvoyee;
        DateCandidature = le;
        MarquerModifie();
    }

    /// <summary>Écarte l'offre (elle n'est plus proposée).</summary>
    public void Ecarter()
    {
        Statut = StatutOffrePublique.Ecartee;
        MarquerModifie();
    }

    /// <summary>Remet l'offre à l'étude (annule un écart ou une candidature notée par erreur).</summary>
    public void RemettreALEtude()
    {
        Statut = StatutOffrePublique.AEtudier;
        DateCandidature = null;
        MarquerModifie();
    }

    /// <summary>Vrai si la période d'inscription est terminée à cette date.</summary>
    public bool EstExpiree(DateOnly aujourdhui) => FinInscription is { } fin && fin < aujourdhui;

    /// <summary>Jours restants pour postuler (0 = dernier jour), ou null sans date limite ou une fois expirée.</summary>
    public int? JoursRestants(DateOnly aujourdhui) =>
        FinInscription is { } fin && fin >= aujourdhui ? fin.DayNumber - aujourdhui.DayNumber : null;

    private void Appliquer(
        string titre,
        string organisme,
        string codeCorps,
        string? lieu,
        string? numeroOffre,
        string? url,
        DateOnly? debutInscription,
        DateOnly? finInscription,
        int? anneesExperienceExigees,
        string? exigences)
    {
        var titreValide = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTexte);
        var organismeValide = Guard.AgainstNullOrWhiteSpace(organisme, nameof(Organisme), LongueurMaxTexte);
        var corps = CorpsEmploiPublics.Trouver(codeCorps)
            ?? throw new DomainException("Le corps d'emploi n'est pas reconnu.");
        var lieuValide = Guard.Optionnel(lieu, nameof(Lieu), LongueurMaxCourt);
        var numeroValide = Guard.Optionnel(numeroOffre, nameof(NumeroOffre), LongueurMaxCourt);
        var urlValide = Guard.UrlOptionnelle(url, nameof(Url), LongueurMaxUrl);
        var exigencesValides = Guard.Optionnel(exigences, nameof(Exigences), LongueurMaxExigences);

        if (debutInscription is { } debut && finInscription is { } fin && fin < debut)
        {
            throw new DomainException("La fin de l'inscription ne peut pas précéder son début.");
        }

        if (anneesExperienceExigees is { } annees && (annees < 0 || annees > 40))
        {
            throw new DomainException("Les années d'expérience exigées doivent être comprises entre 0 et 40.");
        }

        Titre = titreValide;
        Organisme = organismeValide;
        CodeCorps = corps.Code;
        Lieu = lieuValide;
        NumeroOffre = numeroValide;
        Url = urlValide;
        DebutInscription = debutInscription;
        FinInscription = finInscription;
        AnneesExperienceExigees = anneesExperienceExigees;
        Exigences = exigencesValides;
    }
}
