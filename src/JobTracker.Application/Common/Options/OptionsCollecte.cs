namespace JobTracker.Application.Common.Options;

/// <summary>
/// Options de la collecte quotidienne des offres suggérées, lues dans la section <c>Offres:Collecte</c>
/// (liaison faite par l'Infrastructure : la couche Application ne dépend pas de la configuration).
/// </summary>
/// <remarks>
/// Les listes sont vides par défaut et remplacées par <see cref="MotsClesParDefaut"/> et <see cref="LieuxParDefaut"/>
/// tant qu'elles le restent : la liaison de configuration ajoute des éléments à une liste existante au lieu de la
/// remplacer, des valeurs par défaut placées dans la liste s'additionneraient donc à celles de la configuration.
/// </remarks>
public sealed class OptionsCollecte
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Offres:Collecte";

    /// <summary>Mots-clés recherchés par défaut.</summary>
    public static readonly IReadOnlyList<string> MotsClesParDefaut =
        [".NET", "C#", "Angular", "développeur full stack .NET"];

    /// <summary>Villes recherchées par défaut (grandes villes du Québec, dont Lanaudière et les Laurentides).</summary>
    public static readonly IReadOnlyList<string> LieuxParDefaut =
        ["Montréal", "Laval", "Terrebonne", "Joliette", "Trois-Rivières", "Sherbrooke", "Gatineau", "Québec", "Lévis"];

    /// <summary>Mots-clés recherchés ; vide pour <see cref="MotsClesParDefaut"/>.</summary>
    public List<string> MotsCles { get; set; } = [];

    /// <summary>Villes recherchées ; vide pour <see cref="LieuxParDefaut"/>.</summary>
    public List<string> Lieux { get; set; } = [];

    /// <summary>Ancienneté maximale des offres, en jours.</summary>
    public int JoursMax { get; set; } = 2;

    /// <summary>Nombre maximal d'offres demandées par recherche (mots-clés × lieu).</summary>
    public int NombreMaxParRecherche { get; set; } = 20;

    /// <summary>Nombre maximal de nouvelles offres analysées par l'IA à chaque collecte (maîtrise du coût).</summary>
    public int MaxAnalysesIaParCollecte { get; set; } = 20;

    /// <summary>Heure locale de la collecte quotidienne, au format <c>HH:mm</c>.</summary>
    public string HeureLocale { get; set; } = "07:30";

    /// <summary>Fuseau horaire de <see cref="HeureLocale"/> (identifiant IANA, ex. « America/Toronto »).</summary>
    public string FuseauHoraire { get; set; } = "America/Toronto";

    /// <summary>Active la collecte quotidienne automatique (la collecte manuelle reste toujours possible).</summary>
    public bool Active { get; set; } = true;

    /// <summary>Mots-clés effectifs : ceux de la configuration (nettoyés, sans doublon), sinon ceux par défaut.</summary>
    public IReadOnlyList<string> ObtenirMotsCles() => Effectifs(MotsCles, MotsClesParDefaut);

    /// <summary>Villes effectives : celles de la configuration (nettoyées, sans doublon), sinon celles par défaut.</summary>
    public IReadOnlyList<string> ObtenirLieux() => Effectifs(Lieux, LieuxParDefaut);

    private static IReadOnlyList<string> Effectifs(List<string>? valeurs, IReadOnlyList<string> parDefaut)
    {
        var nettoyees = (valeurs ?? Enumerable.Empty<string>())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return nettoyees.Count > 0 ? nettoyees : parDefaut;
    }
}
