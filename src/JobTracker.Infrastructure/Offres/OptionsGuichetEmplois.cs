namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Options du Guichet-Emplois du gouvernement du Canada, lues dans la section <c>Offres:GuichetEmplois</c>.
/// </summary>
/// <remarks>
/// Le Guichet-Emplois publie, pour chaque recherche, un flux Atom officiel (lien « Flux RSS » des résultats). Ce flux
/// ne demande aucune clé : la source est donc active par défaut, et se coupe avec <c>Offres:GuichetEmplois:Active</c>.
/// Il regroupe les offres publiées directement sur le Guichet-Emplois et celles de ses partenaires (Québec emploi,
/// Jobillico, Talent.com…), mais ne couvre que les derniers jours : il convient à une collecte quotidienne.
/// </remarks>
public sealed class OptionsGuichetEmplois
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Offres:GuichetEmplois";

    /// <summary>Flux de la version française du site : titres et lieux arrivent en français.</summary>
    public const string UrlFluxParDefaut = "https://www.guichetemplois.gc.ca/jobsearch/feed/jobSearchRSSfeed";

    /// <summary>
    /// Délai minimal entre deux requêtes, en secondes. Le fichier robots.txt du site demande 5 secondes
    /// (<c>Crawl-delay: 5</c>) : la valeur configurée ne descend jamais sous ce seuil, sauf 0 pour les tests.
    /// </summary>
    public const int DelaiMinimalSecondes = 5;

    /// <summary>Active la source (vrai par défaut : le flux est public et sans clé).</summary>
    public bool Active { get; set; } = true;

    /// <summary>Adresse du flux (modifiable pour un serveur de test).</summary>
    public string UrlFlux { get; set; } = UrlFluxParDefaut;

    /// <summary>Délai entre deux requêtes, en secondes (5 par défaut, comme le demande le site).</summary>
    public int DelaiEntreRequetesSecondes { get; set; } = DelaiMinimalSecondes;

    /// <summary>Délai effectivement appliqué : 0 reste 0 (tests), sinon au moins <see cref="DelaiMinimalSecondes"/>.</summary>
    public TimeSpan DelaiEntreRequetes() =>
        DelaiEntreRequetesSecondes <= 0
            ? TimeSpan.Zero
            : TimeSpan.FromSeconds(Math.Max(DelaiMinimalSecondes, DelaiEntreRequetesSecondes));
}
