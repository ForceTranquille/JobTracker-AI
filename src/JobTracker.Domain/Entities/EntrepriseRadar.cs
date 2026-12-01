using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Entreprise gardée sous le radar de recrutement (favori) : statut de la démarche, contact noté à la main,
/// notes et nombre d'offres actives observé aux dernières recherches (pour la tendance).
/// </summary>
public sealed class EntrepriseRadar : BaseEntity
{
    /// <summary>Longueur maximale du nom (identique à celle d'une entreprise).</summary>
    public const int LongueurMaxNom = Entreprise.LongueurMaxNom;

    /// <summary>Longueur maximale de la ville et du secteur.</summary>
    public const int LongueurMaxCourt = 100;

    /// <summary>Longueur maximale du nom et du poste du contact.</summary>
    public const int LongueurMaxContact = 200;

    /// <summary>Longueur maximale d'une adresse courriel (RFC 5321).</summary>
    public const int LongueurMaxCourriel = 320;

    /// <summary>Longueur maximale d'une URL.</summary>
    public const int LongueurMaxUrl = 2_000;

    /// <summary>Longueur maximale des notes.</summary>
    public const int LongueurMaxNotes = 4_000;

    /// <summary>Longueur maximale de la clé des critères d'observation.</summary>
    public const int LongueurMaxCriteres = 300;

    /// <summary>Libellés des statuts, repris dans la chronologie.</summary>
    public static readonly IReadOnlyDictionary<StatutRadar, string> LibellesStatut = new Dictionary<StatutRadar, string>
    {
        [StatutRadar.AContacter] = "À contacter",
        [StatutRadar.Contactee] = "Contactée",
        [StatutRadar.CandidatureEnvoyee] = "Candidature envoyée",
        [StatutRadar.EnDiscussion] = "En discussion",
        [StatutRadar.PasPourMoi] = "Pas pour moi",
    };

    private readonly List<EvenementRadar> _evenements = [];

    /// <summary>Constructeur réservé à EF Core.</summary>
    private EntrepriseRadar()
    {
    }

    /// <summary>Nom de l'entreprise (ex. « Desjardins »).</summary>
    public string Nom { get; private set; } = null!;

    /// <summary>Ville ou région où elle a été repérée.</summary>
    public string? Ville { get; private set; }

    /// <summary>Secteur d'activité ou mots-clés de la recherche (ex. « Finance »).</summary>
    public string? Secteur { get; private set; }

    /// <summary>Page carrières de l'entreprise.</summary>
    public string? SiteCarrieres { get; private set; }

    /// <summary>Où en est la démarche.</summary>
    public StatutRadar Statut { get; private set; } = StatutRadar.AContacter;

    /// <summary>Nom du recruteur ou de la personne des RH, noté à la main.</summary>
    public string? ContactNom { get; private set; }

    /// <summary>Poste du contact (ex. « Conseillère en acquisition de talents »).</summary>
    public string? ContactPoste { get; private set; }

    /// <summary>Courriel du contact.</summary>
    public string? ContactCourriel { get; private set; }

    /// <summary>Profil LinkedIn du contact.</summary>
    public string? ContactLinkedIn { get; private set; }

    /// <summary>Notes libres.</summary>
    public string? Notes { get; private set; }

    /// <summary>Nombre d'offres actives observé à la dernière recherche.</summary>
    public int? OffresActives { get; private set; }

    /// <summary>Nombre d'offres actives observé à la recherche précédente (avant le dernier changement).</summary>
    public int? OffresActivesPrecedentes { get; private set; }

    /// <summary>Date de la dernière observation des offres actives (UTC).</summary>
    public DateTime? OffresVuesLeUtc { get; private set; }

    /// <summary>
    /// Critères de la recherche qui a donné <see cref="OffresActives"/> (pays, lieu, métier, secteur) : la tendance
    /// ne compare que des observations faites avec les mêmes critères.
    /// </summary>
    public string? CriteresObservation { get; private set; }

    /// <summary>Chronologie de la démarche (changements de statut et démarches notées).</summary>
    public IReadOnlyCollection<EvenementRadar> Evenements => _evenements.AsReadOnly();

    /// <summary>Crée une entreprise sous le radar, au statut « À contacter ».</summary>
    /// <exception cref="DomainException">Si le nom est vide, trop long ou sans lettre ni chiffre.</exception>
    public static EntrepriseRadar Creer(string nom, string? ville = null, string? secteur = null)
    {
        var valeur = Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom);
        if (EntrepriseSuivie.Normaliser(valeur).Length == 0)
        {
            throw new DomainException("Le nom de l'entreprise doit contenir au moins une lettre ou un chiffre.");
        }

        return new EntrepriseRadar
        {
            Nom = valeur,
            Ville = Guard.Optionnel(ville, nameof(Ville), LongueurMaxCourt),
            Secteur = Guard.Optionnel(secteur, nameof(Secteur), LongueurMaxCourt),
        };
    }

    /// <summary>Indique si un nom d'employeur désigne cette entreprise (mêmes règles qu'une entreprise suivie).</summary>
    public bool Correspond(string? nomEntreprise) => EntrepriseSuivie.Creer(Nom).Correspond(nomEntreprise);

    /// <summary>Change le statut de la démarche ; le changement est ajouté à la chronologie.</summary>
    public void ChangerStatut(StatutRadar statut, DateTime survenuLeUtc)
    {
        if (!Enum.IsDefined(statut))
        {
            throw new DomainException("Statut inconnu.");
        }

        if (statut != Statut)
        {
            _evenements.Add(EvenementRadar.Creer(
                Id, $"Statut : {LibellesStatut[Statut]} → {LibellesStatut[statut]}", automatique: true, survenuLeUtc));
            Statut = statut;
            MarquerModifie();
        }
    }

    /// <summary>Note une démarche dans la chronologie (« Appel avec la recruteuse », « Courriel envoyé »).</summary>
    /// <exception cref="DomainException">Si la description est vide ou trop longue.</exception>
    public EvenementRadar NoterDemarche(string description, DateTime survenuLeUtc)
    {
        var evenement = EvenementRadar.Creer(Id, description, automatique: false, survenuLeUtc);
        _evenements.Add(evenement);
        MarquerModifie();
        return evenement;
    }

    /// <summary>Met à jour la fiche (champs facultatifs : vide = effacé).</summary>
    /// <exception cref="DomainException">Si un champ est trop long, une URL invalide ou le courriel mal formé.</exception>
    public void MettreAJourFiche(
        string? ville,
        string? secteur,
        string? siteCarrieres,
        string? contactNom,
        string? contactPoste,
        string? contactCourriel,
        string? contactLinkedIn,
        string? notes)
    {
        var courriel = Guard.Optionnel(contactCourriel, nameof(ContactCourriel), LongueurMaxCourriel);
        if (courriel is not null && !EstCourriel(courriel))
        {
            throw new DomainException("Le courriel du contact n'est pas valide.");
        }

        Ville = Guard.Optionnel(ville, nameof(Ville), LongueurMaxCourt);
        Secteur = Guard.Optionnel(secteur, nameof(Secteur), LongueurMaxCourt);
        SiteCarrieres = Guard.UrlOptionnelle(siteCarrieres, nameof(SiteCarrieres), LongueurMaxUrl);
        ContactNom = Guard.Optionnel(contactNom, nameof(ContactNom), LongueurMaxContact);
        ContactPoste = Guard.Optionnel(contactPoste, nameof(ContactPoste), LongueurMaxContact);
        ContactCourriel = courriel;
        ContactLinkedIn = Guard.UrlOptionnelle(contactLinkedIn, nameof(ContactLinkedIn), LongueurMaxUrl);
        Notes = Guard.Optionnel(notes, nameof(Notes), LongueurMaxNotes);
        MarquerModifie();
    }

    /// <summary>
    /// Enregistre le nombre d'offres actives observé avec des critères de recherche donnés. Avec les mêmes critères
    /// qu'à la dernière observation, un nombre différent devient la nouvelle valeur et l'ancien sert de point de
    /// comparaison (la tendance). Avec d'autres critères (autre ville, autre métier), le nombre repart comme nouvelle
    /// base, sans tendance : comparer deux recherches différentes n'aurait pas de sens.
    /// </summary>
    public void EnregistrerOffresActives(int nombre, string? criteres, DateTime observeLeUtc)
    {
        Guard.AgainstNegative(nombre, nameof(OffresActives));
        var cle = Guard.Optionnel(criteres, nameof(CriteresObservation), LongueurMaxCriteres) ?? string.Empty;

        if (CriteresObservation != cle)
        {
            CriteresObservation = cle;
            OffresActivesPrecedentes = null;
            OffresActives = nombre;
        }
        else if (OffresActives != nombre)
        {
            OffresActivesPrecedentes = OffresActives;
            OffresActives = nombre;
        }

        OffresVuesLeUtc = observeLeUtc;
        MarquerModifie();
    }

    /// <summary>Écart avec l'observation précédente (positif : l'entreprise recrute davantage), ou null.</summary>
    public int? Tendance => OffresActives is { } actuel && OffresActivesPrecedentes is { } avant ? actuel - avant : null;

    private static bool EstCourriel(string valeur)
    {
        var arobase = valeur.IndexOf('@');
        return arobase > 0
            && arobase == valeur.LastIndexOf('@')
            && valeur.IndexOf('.', arobase) > arobase + 1
            && !valeur.EndsWith('.')
            && !valeur.Any(char.IsWhiteSpace);
    }
}
