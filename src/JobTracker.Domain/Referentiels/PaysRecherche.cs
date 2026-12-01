using System.Collections.ObjectModel;

namespace JobTracker.Domain.Referentiels;

/// <summary>
/// Pays dans lesquels une veille peut chercher des offres, par code ISO 3166-1 alpha-2 en minuscules
/// (« ca », « us », « fr », « ma », « ae »…).
/// </summary>
public static class PaysRecherche
{
    /// <summary>Code du pays utilisé par défaut (Canada).</summary>
    public const string ParDefaut = "ca";

    /// <summary>Pays connus : code → (libellé français, nom anglais transmis aux API, région).</summary>
    public static readonly IReadOnlyDictionary<string, InfoPays> Tous = new ReadOnlyDictionary<string, InfoPays>(
        new Dictionary<string, InfoPays>(StringComparer.OrdinalIgnoreCase)
        {
            ["ca"] = new("Canada", "Canada", RegionPays.AmeriqueDuNord),
            ["us"] = new("États-Unis", "United States", RegionPays.AmeriqueDuNord),
            ["fr"] = new("France", "France", RegionPays.Europe),
            ["be"] = new("Belgique", "Belgium", RegionPays.Europe),
            ["ch"] = new("Suisse", "Switzerland", RegionPays.Europe),
            ["gb"] = new("Royaume-Uni", "United Kingdom", RegionPays.Europe),
            ["de"] = new("Allemagne", "Germany", RegionPays.Europe),
            ["nl"] = new("Pays-Bas", "Netherlands", RegionPays.Europe),
            ["es"] = new("Espagne", "Spain", RegionPays.Europe),
            ["it"] = new("Italie", "Italy", RegionPays.Europe),
            ["lu"] = new("Luxembourg", "Luxembourg", RegionPays.Europe),
            ["ma"] = new("Maroc", "Morocco", RegionPays.Maghreb),
            ["ae"] = new("Émirats arabes unis", "United Arab Emirates", RegionPays.Golfe),
            ["sa"] = new("Arabie saoudite", "Saudi Arabia", RegionPays.Golfe),
            ["qa"] = new("Qatar", "Qatar", RegionPays.Golfe),
            ["kw"] = new("Koweït", "Kuwait", RegionPays.Golfe),
            ["bh"] = new("Bahreïn", "Bahrain", RegionPays.Golfe),
            ["om"] = new("Oman", "Oman", RegionPays.Golfe),
        });

    /// <summary>Indique si le code désigne un pays connu (casse et espaces ignorés).</summary>
    public static bool EstConnu(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Tous.ContainsKey(code.Trim());

    /// <summary>Code nettoyé (minuscules, sans espaces) ; <see cref="ParDefaut"/> s'il est vide.</summary>
    public static string Normaliser(string? code) =>
        string.IsNullOrWhiteSpace(code) ? ParDefaut : code.Trim().ToLowerInvariant();

    /// <summary>Pays où les offres des TI sont surtout rédigées en français (sinon, en anglais).</summary>
    private static readonly HashSet<string> _francophones = new(StringComparer.OrdinalIgnoreCase) { "fr", "be", "ch", "lu", "ma" };

    /// <summary>
    /// Langue des intitulés à chercher : « fr » pour la France, la Belgique, la Suisse, le Luxembourg et le Maroc,
    /// « mixte » pour le Canada (français et anglais), « en » ailleurs (États-Unis, Royaume-Uni, Golfe, Allemagne…).
    /// </summary>
    public static string LangueOffres(string? code)
    {
        var pays = Normaliser(code);
        return pays == "ca" ? "mixte" : _francophones.Contains(pays) ? "fr" : "en";
    }

    /// <summary>Nom anglais du pays (utilisé comme lieu par les API quand aucune ville n'est donnée).</summary>
    public static string NomAnglais(string code) =>
        Tous.TryGetValue(code.Trim(), out var info) ? info.NomAnglais : code;
}

/// <summary>Informations d'un pays de recherche.</summary>
/// <param name="Libelle">Nom affiché, en français.</param>
/// <param name="NomAnglais">Nom transmis aux API d'offres comme lieu.</param>
/// <param name="Region">Regroupement affiché dans l'interface.</param>
public sealed record InfoPays(string Libelle, string NomAnglais, RegionPays Region);

/// <summary>Regroupement des pays dans l'interface.</summary>
public enum RegionPays
{
    /// <summary>Canada et États-Unis.</summary>
    AmeriqueDuNord,

    /// <summary>Pays d'Europe.</summary>
    Europe,

    /// <summary>Maroc.</summary>
    Maghreb,

    /// <summary>Pays du Golfe.</summary>
    Golfe,
}
