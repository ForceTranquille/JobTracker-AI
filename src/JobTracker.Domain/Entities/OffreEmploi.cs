using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Offre d'emploi publiée par une entreprise, avec les compétences qu'elle demande.
/// </summary>
public sealed class OffreEmploi : BaseEntity
{
    /// <summary>Longueur maximale du titre.</summary>
    public const int LongueurMaxTitre = 200;

    /// <summary>Longueur maximale de l'URL.</summary>
    public const int LongueurMaxUrl = 2000;

    /// <summary>Longueur maximale de la localisation.</summary>
    public const int LongueurMaxLocalisation = 200;

    private readonly List<CompetenceRequise> _competences = [];

    /// <summary>Constructeur réservé à EF Core.</summary>
    private OffreEmploi()
    {
    }

    /// <summary>Intitulé du poste.</summary>
    public string Titre { get; private set; } = null!;

    /// <summary>Description complète de l'offre.</summary>
    public string Description { get; private set; } = null!;

    /// <summary>Lien vers l'offre d'origine (URL absolue http ou https), si connu.</summary>
    public string? Url { get; private set; }

    /// <summary>Identifiant de l'entreprise qui publie l'offre.</summary>
    public Guid EntrepriseId { get; private set; }

    /// <summary>Lieu de travail (ville, région), si connu.</summary>
    public string? Localisation { get; private set; }

    /// <summary>Type de contrat.</summary>
    public TypeEmploi TypeEmploi { get; private set; }

    /// <summary>Mode de travail (présentiel, hybride, télétravail).</summary>
    public ModeTravail ModeTravail { get; private set; }

    /// <summary>Fourchette salariale annoncée, si connue.</summary>
    public Salaire? Salaire { get; private set; }

    /// <summary>Date de publication de l'offre, si connue.</summary>
    public DateOnly? DatePublication { get; private set; }

    /// <summary>Compétences demandées par l'offre (noms uniques, sans tenir compte de la casse).</summary>
    public IReadOnlyCollection<CompetenceRequise> Competences => _competences.AsReadOnly();

    /// <summary>
    /// Crée une offre d'emploi validée.
    /// </summary>
    /// <exception cref="DomainException">
    /// Si le titre ou la description est vide, si l'entreprise n'est pas précisée ou si l'URL est invalide.
    /// </exception>
    public static OffreEmploi Creer(
        string titre,
        string description,
        Guid entrepriseId,
        TypeEmploi typeEmploi = TypeEmploi.TempsPlein,
        ModeTravail modeTravail = ModeTravail.Presentiel,
        string? url = null,
        string? localisation = null,
        Salaire? salaire = null,
        DateOnly? datePublication = null) =>
        new()
        {
            Titre = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTitre),
            Description = Guard.AgainstNullOrWhiteSpace(description, nameof(Description)),
            EntrepriseId = Guard.AgainstEmpty(entrepriseId, nameof(EntrepriseId)),
            TypeEmploi = typeEmploi,
            ModeTravail = modeTravail,
            Url = Guard.UrlOptionnelle(url, nameof(Url), LongueurMaxUrl),
            Localisation = Guard.Optionnel(localisation, nameof(Localisation), LongueurMaxLocalisation),
            Salaire = salaire,
            DatePublication = datePublication,
        };

    /// <summary>
    /// Modifie les informations de l'offre (les compétences et le salaire ont leurs propres méthodes).
    /// </summary>
    /// <exception cref="DomainException">
    /// Si le titre ou la description est vide, si l'entreprise n'est pas précisée ou si l'URL est invalide.
    /// </exception>
    public void Modifier(
        string titre,
        string description,
        Guid entrepriseId,
        TypeEmploi typeEmploi,
        ModeTravail modeTravail,
        string? url,
        string? localisation,
        DateOnly? datePublication)
    {
        // Tout est validé avant la moindre affectation : une valeur refusée laisse l'offre intacte.
        var titreValide = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTitre);
        var descriptionValide = Guard.AgainstNullOrWhiteSpace(description, nameof(Description));
        var entrepriseValide = Guard.AgainstEmpty(entrepriseId, nameof(EntrepriseId));
        var urlValide = Guard.UrlOptionnelle(url, nameof(Url), LongueurMaxUrl);
        var localisationValide = Guard.Optionnel(localisation, nameof(Localisation), LongueurMaxLocalisation);

        Titre = titreValide;
        Description = descriptionValide;
        EntrepriseId = entrepriseValide;
        TypeEmploi = typeEmploi;
        ModeTravail = modeTravail;
        Url = urlValide;
        Localisation = localisationValide;
        DatePublication = datePublication;
        MarquerModifie();
    }

    /// <summary>
    /// Remplace toutes les compétences demandées par celles fournies.
    /// </summary>
    /// <exception cref="DomainException">Si deux compétences portent le même nom (sans tenir compte de la casse).</exception>
    public void RemplacerCompetences(IEnumerable<CompetenceRequise> competences)
    {
        ArgumentNullException.ThrowIfNull(competences);
        var nouvelles = competences.ToList();
        if (nouvelles.GroupBy(c => c.Nom.Trim(), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
        {
            throw new DomainException("Chaque compétence ne doit apparaître qu'une seule fois dans l'offre.");
        }

        _competences.Clear();
        _competences.AddRange(nouvelles);
        MarquerModifie();
    }

    /// <summary>
    /// Ajoute une compétence demandée.
    /// </summary>
    /// <exception cref="DomainException">Si une compétence du même nom (sans tenir compte de la casse) existe déjà.</exception>
    public void AjouterCompetence(CompetenceRequise competence)
    {
        ArgumentNullException.ThrowIfNull(competence);

        if (_competences.Any(c => c.PorteLeNom(competence.Nom)))
        {
            throw new DomainException($"La compétence « {competence.Nom} » est déjà présente dans l'offre.");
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
        var competence = _competences.FirstOrDefault(c => c.PorteLeNom(nom))
            ?? throw new DomainException($"La compétence « {nom} » est absente de l'offre.");

        _competences.Remove(competence);
        MarquerModifie();
    }

    /// <summary>
    /// Définit ou efface (<c>null</c>) la fourchette salariale.
    /// </summary>
    public void DefinirSalaire(Salaire? salaire)
    {
        Salaire = salaire;
        MarquerModifie();
    }
}
