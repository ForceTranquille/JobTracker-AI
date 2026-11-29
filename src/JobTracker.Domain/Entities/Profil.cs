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
