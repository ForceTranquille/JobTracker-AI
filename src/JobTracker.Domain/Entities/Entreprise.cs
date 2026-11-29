using JobTracker.Domain.Common;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Employeur qui publie des offres d'emploi.
/// </summary>
public sealed class Entreprise : BaseEntity
{
    /// <summary>Longueur maximale du nom.</summary>
    public const int LongueurMaxNom = 200;

    /// <summary>Longueur maximale de la ville et du secteur.</summary>
    public const int LongueurMaxTexteCourt = 100;

    /// <summary>Longueur maximale du site web.</summary>
    public const int LongueurMaxSiteWeb = 500;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Entreprise()
    {
    }

    /// <summary>Nom de l'entreprise.</summary>
    public string Nom { get; private set; } = null!;

    /// <summary>Ville du siège ou de l'établissement, si connue.</summary>
    public string? Ville { get; private set; }

    /// <summary>Secteur d'activité, si connu.</summary>
    public string? Secteur { get; private set; }

    /// <summary>Site web (URL absolue http ou https), si connu.</summary>
    public string? SiteWeb { get; private set; }

    /// <summary>
    /// Crée une entreprise validée.
    /// </summary>
    /// <exception cref="DomainException">Si le nom est vide ou trop long, ou si le site web est invalide.</exception>
    public static Entreprise Creer(string nom, string? ville = null, string? secteur = null, string? siteWeb = null)
    {
        var entreprise = new Entreprise
        {
            Nom = Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom),
        };
        entreprise.AppliquerCoordonnees(ville, secteur, siteWeb);
        return entreprise;
    }

    /// <summary>
    /// Change le nom de l'entreprise.
    /// </summary>
    /// <exception cref="DomainException">Si le nom est vide ou trop long.</exception>
    public void Renommer(string nom)
    {
        Nom = Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom);
        MarquerModifie();
    }

    /// <summary>
    /// Remplace la ville, le secteur et le site web. Une valeur vide efface le champ.
    /// </summary>
    /// <exception cref="DomainException">Si un champ est trop long ou si le site web est invalide.</exception>
    public void ModifierCoordonnees(string? ville, string? secteur, string? siteWeb)
    {
        AppliquerCoordonnees(ville, secteur, siteWeb);
        MarquerModifie();
    }

    private void AppliquerCoordonnees(string? ville, string? secteur, string? siteWeb)
    {
        Ville = Guard.Optionnel(ville, nameof(Ville), LongueurMaxTexteCourt);
        Secteur = Guard.Optionnel(secteur, nameof(Secteur), LongueurMaxTexteCourt);
        SiteWeb = Guard.UrlOptionnelle(siteWeb, nameof(SiteWeb), LongueurMaxSiteWeb);
    }
}
