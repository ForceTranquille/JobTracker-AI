using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Offre d'emploi collectée automatiquement auprès d'une source externe (API d'offres d'emploi), notée par
/// rapport au profil, puis traitée par l'utilisateur : ignorée, restaurée ou ajoutée à ses candidatures.
/// </summary>
/// <remarks>
/// <para>
/// Racine d'agrégat distincte de <see cref="OffreEmploi"/> : tant qu'elle n'est pas ajoutée, une suggestion
/// n'a ni entreprise ni candidature. Le couple (<see cref="Source"/>, <see cref="IdExterne"/>) l'identifie
/// de façon unique, ce qui permet de ne jamais collecter deux fois la même offre.
/// </para>
/// <para>
/// Cycle de vie : <see cref="StatutSuggestion.Nouvelle"/> ⇄ <see cref="StatutSuggestion.Ignoree"/>, puis
/// <see cref="StatutSuggestion.Ajoutee"/> (état final) depuis l'un ou l'autre.
/// </para>
/// </remarks>
public sealed class OffreSuggeree : BaseEntity
{
    /// <summary>Longueur maximale du nom de la source (ex. « Adzuna »).</summary>
    public const int LongueurMaxSource = 50;

    /// <summary>Longueur maximale de l'identifiant de l'offre chez la source.</summary>
    public const int LongueurMaxIdExterne = 200;

    /// <summary>Longueur maximale du titre (identique à celle d'une offre d'emploi).</summary>
    public const int LongueurMaxTitre = OffreEmploi.LongueurMaxTitre;

    /// <summary>Longueur maximale du nom de l'entreprise (identique à celle d'une entreprise).</summary>
    public const int LongueurMaxNomEntreprise = Entreprise.LongueurMaxNom;

    /// <summary>Longueur maximale du lieu (identique à la localisation d'une offre d'emploi).</summary>
    public const int LongueurMaxLieu = OffreEmploi.LongueurMaxLocalisation;

    /// <summary>Longueur maximale de l'URL (identique à celle d'une offre d'emploi).</summary>
    public const int LongueurMaxUrl = OffreEmploi.LongueurMaxUrl;

    /// <summary>Longueur maximale de l'extrait de la description.</summary>
    public const int LongueurMaxExtrait = 4000;

    /// <summary>Longueur maximale du code de pays.</summary>
    public const int LongueurMaxPays = 10;

    /// <summary>Longueur maximale du nom de la veille d'origine (identique à celle d'une veille).</summary>
    public const int LongueurMaxNomVeille = Veille.LongueurMaxNom;

    private readonly List<CompetenceRequise> _competences = [];

    /// <summary>Constructeur réservé à EF Core.</summary>
    private OffreSuggeree()
    {
    }

    /// <summary>Source de l'offre (ex. « Adzuna », « Exemple »).</summary>
    public string Source { get; private set; } = null!;

    /// <summary>Identifiant de l'offre chez la source (unique pour une même source).</summary>
    public string IdExterne { get; private set; } = null!;

    /// <summary>Intitulé du poste.</summary>
    public string Titre { get; private set; } = null!;

    /// <summary>Nom de l'employeur, tel que fourni par la source.</summary>
    public string NomEntreprise { get; private set; } = null!;

    /// <summary>Lieu de travail, si connu.</summary>
    public string? Lieu { get; private set; }

    /// <summary>Lien vers l'offre d'origine (URL absolue http ou https).</summary>
    public string Url { get; private set; } = null!;

    /// <summary>Extrait de la description (peut être vide si la source n'en fournit pas).</summary>
    public string Extrait { get; private set; } = null!;

    /// <summary>Date de publication de l'offre, si connue.</summary>
    public DateOnly? DatePublication { get; private set; }

    /// <summary>Fourchette salariale annoncée, si connue.</summary>
    public Salaire? Salaire { get; private set; }

    /// <summary>Score de correspondance avec le profil, s'il a pu être calculé.</summary>
    public ScoreCorrespondance? Score { get; private set; }

    /// <summary>Compétences extraites de l'offre (noms uniques, sans tenir compte de la casse).</summary>
    public IReadOnlyCollection<CompetenceRequise> Competences => _competences.AsReadOnly();

    /// <summary>État de la suggestion.</summary>
    public StatutSuggestion Statut { get; private set; }

    /// <summary>Candidature créée à partir de la suggestion, une fois celle-ci ajoutée.</summary>
    public Guid? CandidatureId { get; private set; }

    /// <summary>Moment (UTC) de la collecte.</summary>
    public DateTime CollecteeLeUtc { get; private set; }

    /// <summary>Code du pays de la recherche qui a trouvé l'offre (voir <see cref="PaysRecherche"/>), si connu.</summary>
    public string? Pays { get; private set; }

    /// <summary>
    /// Nom de la veille qui a trouvé l'offre (ex. « C# back-end ») ; « Entreprise suivie » pour une recherche par
    /// employeur ; <c>null</c> pour les critères par défaut de la configuration.
    /// </summary>
    public string? NomVeille { get; private set; }

    /// <summary>Mode de travail déduit du texte de l'offre, s'il est mentionné.</summary>
    public ModeTravail? ModeTravail { get; private set; }

    /// <summary>
    /// Crée une suggestion validée, au statut <see cref="StatutSuggestion.Nouvelle"/>.
    /// </summary>
    /// <exception cref="DomainException">
    /// Si un champ obligatoire est vide ou trop long, ou si l'URL n'est pas une URL absolue http ou https.
    /// </exception>
    public static OffreSuggeree Creer(
        string source,
        string idExterne,
        string titre,
        string nomEntreprise,
        string url,
        string? extrait,
        DateTime collecteeLeUtc,
        string? lieu = null,
        DateOnly? datePublication = null,
        Salaire? salaire = null,
        string? pays = null,
        string? nomVeille = null,
        ModeTravail? modeTravail = null)
    {
        var urlValide = Guard.UrlOptionnelle(url, nameof(Url), LongueurMaxUrl)
            ?? throw new DomainException($"Le champ « {nameof(Url)} » est obligatoire.");

        return new OffreSuggeree
        {
            Source = Guard.AgainstNullOrWhiteSpace(source, nameof(Source), LongueurMaxSource),
            IdExterne = Guard.AgainstNullOrWhiteSpace(idExterne, nameof(IdExterne), LongueurMaxIdExterne),
            Titre = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTitre),
            NomEntreprise = Guard.AgainstNullOrWhiteSpace(nomEntreprise, nameof(NomEntreprise), LongueurMaxNomEntreprise),
            Url = urlValide,
            Extrait = Guard.AgainstLongueurMax((extrait ?? string.Empty).Trim(), LongueurMaxExtrait, nameof(Extrait)),
            Lieu = Guard.Optionnel(lieu, nameof(Lieu), LongueurMaxLieu),
            DatePublication = datePublication,
            Salaire = salaire,
            CollecteeLeUtc = collecteeLeUtc,
            Pays = Guard.Optionnel(pays?.ToLowerInvariant(), nameof(Pays), LongueurMaxPays),
            NomVeille = Guard.Optionnel(nomVeille, nameof(NomVeille), LongueurMaxNomVeille),
            ModeTravail = modeTravail,
            Statut = StatutSuggestion.Nouvelle,
        };
    }

    /// <summary>
    /// Remplace les compétences de la suggestion. Une compétence dont le nom (casse ignorée) est déjà présent
    /// dans la séquence est ignorée : la première occurrence l'emporte.
    /// </summary>
    public void DefinirCompetences(IEnumerable<CompetenceRequise> competences)
    {
        ArgumentNullException.ThrowIfNull(competences);

        _competences.Clear();
        foreach (var competence in competences)
        {
            if (competence is null || _competences.Any(c => c.PorteLeNom(competence.Nom)))
            {
                continue;
            }

            _competences.Add(competence);
        }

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
    /// Écarte la suggestion. Sans effet si elle est déjà ignorée.
    /// </summary>
    /// <exception cref="DomainException">Si la suggestion a déjà été ajoutée aux candidatures.</exception>
    public void Ignorer()
    {
        VerifierNonAjoutee("d'ignorer");
        if (Statut == StatutSuggestion.Ignoree)
        {
            return;
        }

        Statut = StatutSuggestion.Ignoree;
        MarquerModifie();
    }

    /// <summary>
    /// Remet une suggestion ignorée parmi les nouvelles. Sans effet si elle est déjà nouvelle.
    /// </summary>
    /// <exception cref="DomainException">Si la suggestion a déjà été ajoutée aux candidatures.</exception>
    public void Restaurer()
    {
        VerifierNonAjoutee("de restaurer");
        if (Statut == StatutSuggestion.Nouvelle)
        {
            return;
        }

        Statut = StatutSuggestion.Nouvelle;
        MarquerModifie();
    }

    /// <summary>
    /// Indique que la suggestion a été ajoutée aux candidatures (état final).
    /// </summary>
    /// <param name="candidatureId">Candidature créée à partir de la suggestion.</param>
    /// <exception cref="DomainException">
    /// Si l'identifiant est vide ou si la suggestion a déjà été ajoutée.
    /// </exception>
    public void MarquerAjoutee(Guid candidatureId)
    {
        Guard.AgainstEmpty(candidatureId, nameof(CandidatureId));
        VerifierNonAjoutee("d'ajouter de nouveau");

        Statut = StatutSuggestion.Ajoutee;
        CandidatureId = candidatureId;
        MarquerModifie();
    }

    private void VerifierNonAjoutee(string action)
    {
        if (Statut == StatutSuggestion.Ajoutee)
        {
            throw new DomainException(
                $"Impossible {action} cette offre suggérée : elle a déjà été ajoutée à vos candidatures.");
        }
    }
}
