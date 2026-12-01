namespace JobTracker.Infrastructure.ContratsPublics;

/// <summary>
/// Options du signal « contrats publics » : données ouvertes du SEAO publiées sur Données Québec
/// (licence CC BY 4.0). Section « Radar:Seao ».
/// </summary>
public sealed class OptionsSeao
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Radar:Seao";

    /// <summary>Adresse par défaut de la description du jeu de données (API CKAN de Données Québec).</summary>
    public const string UrlPaquetParDefaut =
        "https://www.donneesquebec.ca/recherche/api/3/action/package_show?id=d23b2e02-085d-43e5-9e6e-e1d558ebfdd5";

    /// <summary>Active la lecture des contrats (désactivée dans l'environnement de test).</summary>
    public bool Active { get; set; } = true;

    /// <summary>Description du jeu de données SEAO ; la ressource JSON la plus récente y est choisie.</summary>
    public string UrlPaquet { get; set; } = UrlPaquetParDefaut;

    /// <summary>Durée pendant laquelle les contrats lus restent en mémoire (heures).</summary>
    public int DureeCacheHeures { get; set; } = 12;

    /// <summary>Taille maximale du fichier téléchargé (Mo) ; le JSON décompressé peut faire jusqu'à quatre fois plus.</summary>
    public int TailleMaxMo { get; set; } = 40;

    /// <summary>Durée maximale d'un téléchargement complet (description et fichier), en secondes.</summary>
    public int DelaiMaxSecondes { get; set; } = 120;

    /// <summary>
    /// Domaines d'où les fichiers peuvent venir (sous-domaines compris). L'adresse du fichier vient de la description
    /// publiée : on refuse de suivre une adresse, ou une redirection, vers un autre site.
    /// </summary>
    /// <remarks>
    /// Vide par défaut : la liaison de configuration ajoute aux éléments existants d'un tableau, une liste par défaut
    /// ne pourrait donc jamais être réduite. Sans valeur configurée, <see cref="HotesParDefaut"/> s'applique.
    /// </remarks>
    public string[] HotesAutorises { get; set; } = [];

    /// <summary>Domaines autorisés quand aucun n'est configuré.</summary>
    public static readonly IReadOnlyList<string> HotesParDefaut = ["donneesquebec.ca", "seao.gouv.qc.ca"];

    private IEnumerable<string> HotesEffectifs => HotesAutorises is { Length: > 0 } ? HotesAutorises : HotesParDefaut;

    /// <summary>Vrai si l'adresse est en HTTPS sur un des domaines autorisés.</summary>
    public bool EstAutorisee(Uri? adresse) =>
        adresse is { IsAbsoluteUri: true }
        && adresse.Scheme == Uri.UriSchemeHttps
        && HotesEffectifs.Any(h => !string.IsNullOrWhiteSpace(h)
            && (adresse.Host.Equals(h.Trim(), StringComparison.OrdinalIgnoreCase)
                || adresse.Host.EndsWith("." + h.Trim(), StringComparison.OrdinalIgnoreCase)));
}
