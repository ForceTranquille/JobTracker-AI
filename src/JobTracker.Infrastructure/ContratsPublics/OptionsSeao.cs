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

    /// <summary>Taille maximale du fichier téléchargé (Mo).</summary>
    public int TailleMaxMo { get; set; } = 80;
}
