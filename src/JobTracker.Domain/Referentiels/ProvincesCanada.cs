using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace JobTracker.Domain.Referentiels;

/// <summary>Les dix provinces et trois territoires du Canada, pour chercher des postes d'un bout à l'autre du pays.</summary>
public static class ProvincesCanada
{
    /// <summary>Provinces, puis territoires.</summary>
    public static readonly IReadOnlyList<ProvinceCanada> Toutes = new ReadOnlyCollection<ProvinceCanada>(
    [
        // « Quebec » désigne aussi la ville : Montréal est cherchée en plus, pour ne pas s'y limiter.
        new("QC", "Québec", LangueProvince.Francais, ["Quebec", "Montréal"], ["Québec", "Quebec"]),
        new("ON", "Ontario", LangueProvince.Anglais, ["Ontario"], ["Ontario"]),
        new("BC", "Colombie-Britannique", LangueProvince.Anglais, ["British Columbia"], ["Colombie-Britannique", "British Columbia"]),
        new("AB", "Alberta", LangueProvince.Anglais, ["Alberta"], ["Alberta"]),
        new("MB", "Manitoba", LangueProvince.Anglais, ["Manitoba"], ["Manitoba"]),
        new("SK", "Saskatchewan", LangueProvince.Anglais, ["Saskatchewan"], ["Saskatchewan"]),
        new("NS", "Nouvelle-Écosse", LangueProvince.Anglais, ["Nova Scotia"], ["Nouvelle-Écosse", "Nova Scotia"]),
        new("NB", "Nouveau-Brunswick", LangueProvince.Bilingue, ["New Brunswick"], ["Nouveau-Brunswick", "New Brunswick"]),
        new("NL", "Terre-Neuve-et-Labrador", LangueProvince.Anglais, ["Newfoundland and Labrador"], ["Terre-Neuve-et-Labrador", "Newfoundland and Labrador", "Newfoundland"]),
        new("PE", "Île-du-Prince-Édouard", LangueProvince.Anglais, ["Prince Edward Island"], ["Île-du-Prince-Édouard", "Prince Edward Island"]),
        new("YT", "Yukon", LangueProvince.Anglais, ["Yukon"], ["Yukon"]),
        new("NT", "Territoires du Nord-Ouest", LangueProvince.Anglais, ["Northwest Territories"], ["Territoires du Nord-Ouest", "Northwest Territories"]),
        new("NU", "Nunavut", LangueProvince.Anglais, ["Nunavut"], ["Nunavut"]),
    ]);

    /// <summary>Code en majuscules, en fin de segment ou devant un code postal (« Laval, QC ») : « on » est aussi un mot.</summary>
    private static readonly Regex _code = new(
        @"(?:^|[\s,(])(QC|ON|BC|AB|MB|SK|NS|NB|NL|PE|YT|NT|NU)(?=$|\s*[,)]|\s+[A-Z]\d[A-Z])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Province de ce code (casse et espaces ignorés), ou null s'il est vide ou inconnu.</summary>
    public static ProvinceCanada? Trouver(string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? null
            : Toutes.FirstOrDefault(p => string.Equals(p.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Province lue dans le lieu d'une offre (« Toronto, Ontario », « Laval, QC »), ou null si le texte ne la nomme
    /// pas. Le nom doit occuper tout un segment entre virgules : « rue Ontario, Montréal » ne désigne pas l'Ontario.
    /// </summary>
    public static ProvinceCanada? Deduire(string? lieu)
    {
        if (string.IsNullOrWhiteSpace(lieu))
        {
            return null;
        }

        var codes = _code.Matches(lieu);
        if (codes.Count > 0)
        {
            return Trouver(codes[^1].Groups[1].Value);
        }

        // Le segment le plus large est le dernier : « Québec, Ontario » se lit « lieu-dit, province ».
        var segments = lieu.Split([',', '(', ')'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return Enumerable.Reverse(segments)
            .Select(s => Toutes.FirstOrDefault(p => p.Noms.Contains(s, StringComparer.OrdinalIgnoreCase)))
            .FirstOrDefault(p => p is not null);
    }
}

/// <summary>Province ou territoire.</summary>
/// <param name="Code">Code à deux lettres (ex. « QC »).</param>
/// <param name="Libelle">Nom français.</param>
/// <param name="Langue">Langue dans laquelle les postes y sont surtout affichés.</param>
/// <param name="Lieux">Lieux envoyés aux sources d'offres, le plus large d'abord.</param>
/// <param name="Noms">Noms reconnus dans le lieu d'une offre.</param>
public sealed record ProvinceCanada(
    string Code,
    string Libelle,
    LangueProvince Langue,
    IReadOnlyList<string> Lieux,
    IReadOnlyList<string> Noms);

/// <summary>Langue des offres d'une province.</summary>
public enum LangueProvince
{
    /// <summary>Surtout en français (Québec).</summary>
    Francais,

    /// <summary>Surtout en anglais.</summary>
    Anglais,

    /// <summary>Dans les deux langues (Nouveau-Brunswick).</summary>
    Bilingue,
}
