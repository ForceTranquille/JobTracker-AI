using JobTracker.Domain.Common;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Profil professionnel du chercheur d'emploi, utilisé pour calculer les scores de correspondance.
/// </summary>
public sealed class Profil : BaseEntity
{
    /// <summary>Longueur maximale du nom complet et du titre.</summary>
    public const int LongueurMaxTexteCourt = 200;

    /// <summary>Longueur maximale du courriel et de la localité.</summary>
    public const int LongueurMaxCoordonnee = 200;

    /// <summary>Longueur maximale du numéro de téléphone.</summary>
    public const int LongueurMaxTelephone = 40;

    /// <summary>Longueur maximale d'une adresse web (LinkedIn, site).</summary>
    public const int LongueurMaxAdresseWeb = 500;

    private readonly List<Competence> _competences = [];

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Profil()
    {
    }

    /// <summary>Prénom et nom du candidat.</summary>
    public string NomComplet { get; private set; } = null!;

    /// <summary>Titre professionnel (ex. « Développeur Full Stack .NET »).</summary>
    public string Titre { get; private set; } = null!;

    /// <summary>Texte du CV servant à l'analyse de correspondance.</summary>
    public string ResumeCv { get; private set; } = null!;

    /// <summary>Nombre total d'années d'expérience.</summary>
    public int AnneesExperience { get; private set; }

    /// <summary>Courriel où les recruteurs peuvent joindre le candidat (facultatif).</summary>
    public string? Courriel { get; private set; }

    /// <summary>Numéro de téléphone, dans la forme saisie (facultatif).</summary>
    public string? Telephone { get; private set; }

    /// <summary>Ville et province de résidence, ex. « Sainte-Julienne, QC » (facultatif).</summary>
    public string? Localite { get; private set; }

    /// <summary>Adresse du profil LinkedIn (facultative, en http ou https).</summary>
    public string? LinkedIn { get; private set; }

    /// <summary>Portfolio ou GitHub (facultatif, en http ou https).</summary>
    public string? SiteWeb { get; private set; }

    /// <summary>Compétences du candidat (noms uniques, sans tenir compte de la casse).</summary>
    public IReadOnlyCollection<Competence> Competences => _competences.AsReadOnly();

    /// <summary>
    /// Crée un profil validé.
    /// </summary>
    /// <exception cref="DomainException">Si un champ obligatoire est vide ou si les années sont négatives.</exception>
    public static Profil Creer(string nomComplet, string titre, string resumeCv, int anneesExperience) =>
        new()
        {
            NomComplet = Guard.AgainstNullOrWhiteSpace(nomComplet, nameof(NomComplet), LongueurMaxTexteCourt),
            Titre = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTexteCourt),
            ResumeCv = Guard.AgainstNullOrWhiteSpace(resumeCv, nameof(ResumeCv)),
            AnneesExperience = Guard.AgainstNegative(anneesExperience, nameof(AnneesExperience)),
        };

    /// <summary>
    /// Remplace le texte du CV.
    /// </summary>
    /// <exception cref="DomainException">Si le texte est vide.</exception>
    public void MettreAJourCv(string resumeCv)
    {
        ResumeCv = Guard.AgainstNullOrWhiteSpace(resumeCv, nameof(ResumeCv));
        MarquerModifie();
    }

    /// <summary>
    /// Modifie le nom, le titre professionnel et les années d'expérience.
    /// </summary>
    /// <exception cref="DomainException">Si un champ est vide, trop long ou négatif.</exception>
    public void ModifierIdentite(string nomComplet, string titre, int anneesExperience)
    {
        NomComplet = Guard.AgainstNullOrWhiteSpace(nomComplet, nameof(NomComplet), LongueurMaxTexteCourt);
        Titre = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTexteCourt);
        AnneesExperience = Guard.AgainstNegative(anneesExperience, nameof(AnneesExperience));
        MarquerModifie();
    }

    /// <summary>
    /// Remplace les coordonnées affichées en tête du CV adapté. Une valeur vide efface la coordonnée.
    /// </summary>
    /// <exception cref="DomainException">Si une valeur est trop longue, si le courriel n'a pas la forme
    /// « nom@domaine » ou si une adresse web n'est pas en http ou https.</exception>
    public void ModifierCoordonnees(
        string? courriel,
        string? telephone,
        string? localite,
        string? linkedIn,
        string? siteWeb)
    {
        // Une coordonnée tient sur une ligne du CV : un retour à la ligne y créerait de fausses sections.
        if (new[] { courriel, telephone, localite, linkedIn, siteWeb }.Any(v => v is not null && v.Any(char.IsControl)))
        {
            throw new DomainException("Une coordonnée doit tenir sur une seule ligne.");
        }

        var courrielNettoye = Guard.Optionnel(courriel, nameof(Courriel), LongueurMaxCoordonnee);
        if (courrielNettoye is not null && !EstCourrielValide(courrielNettoye))
        {
            throw new DomainException("Le courriel doit avoir la forme nom@domaine.");
        }

        Courriel = courrielNettoye;
        Telephone = Guard.Optionnel(telephone, nameof(Telephone), LongueurMaxTelephone);
        Localite = Guard.Optionnel(localite, nameof(Localite), LongueurMaxCoordonnee);
        LinkedIn = Guard.UrlOptionnelle(linkedIn, nameof(LinkedIn), LongueurMaxAdresseWeb);
        SiteWeb = Guard.UrlOptionnelle(siteWeb, nameof(SiteWeb), LongueurMaxAdresseWeb);
        MarquerModifie();
    }

    /// <summary>
    /// Coordonnées renseignées, dans l'ordre d'affichage sur un CV : localité, courriel, téléphone, LinkedIn,
    /// site web. Les adresses web sont raccourcies (sans « https:// » ni « www. »).
    /// </summary>
    public IReadOnlyList<string> CoordonneesAffichees()
    {
        string?[] valeurs = [Localite, Courriel, Telephone, Raccourcir(LinkedIn), Raccourcir(SiteWeb)];
        return valeurs.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).ToList();
    }

    /// <summary>Retire le schéma, « www. » et la barre oblique finale d'une adresse web.</summary>
    private static string? Raccourcir(string? adresse)
    {
        if (adresse is null)
        {
            return null;
        }

        var texte = adresse.Trim();
        foreach (var prefixe in new[] { "https://", "http://" })
        {
            if (texte.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase))
            {
                texte = texte[prefixe.Length..];
                break;
            }
        }

        if (texte.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        {
            texte = texte[4..];
        }

        return texte.TrimEnd('/');
    }

    /// <summary>Règle du courriel, partagée avec le validateur de l'API : une seule « @ », du texte de part et d'autre, un point dans le domaine, aucun espace.</summary>
    public static bool EstCourrielValide(string valeur)
    {
        ArgumentNullException.ThrowIfNull(valeur);
        var arobase = valeur.IndexOf('@');
        return arobase > 0
            && arobase == valeur.LastIndexOf('@')
            && arobase < valeur.Length - 1
            && valeur[(arobase + 1)..].Contains('.')
            && !valeur[(arobase + 1)..].StartsWith('.')
            && !valeur.EndsWith('.')
            && !valeur.Any(char.IsWhiteSpace);
    }

    /// <summary>
    /// Ajoute une compétence au profil.
    /// </summary>
    /// <exception cref="DomainException">Si une compétence équivalente (même nom, casse ignorée) existe déjà.</exception>
    public void AjouterCompetence(Competence competence)
    {
        ArgumentNullException.ThrowIfNull(competence);

        if (_competences.Any(c => c.EstEquivalente(competence)))
        {
            throw new DomainException($"La compétence « {competence.Nom} » est déjà présente dans le profil.");
        }

        _competences.Add(competence);
        MarquerModifie();
    }

    /// <summary>
    /// Retire la compétence portant ce nom (sans tenir compte de la casse).
    /// </summary>
    /// <exception cref="DomainException">Si aucune compétence ne porte ce nom.</exception>
    public void RetirerCompetence(string nom)
    {
        var competence = _competences.FirstOrDefault(
                c => string.Equals(c.Nom, nom?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException($"La compétence « {nom} » est absente du profil.");

        _competences.Remove(competence);
        MarquerModifie();
    }
}
