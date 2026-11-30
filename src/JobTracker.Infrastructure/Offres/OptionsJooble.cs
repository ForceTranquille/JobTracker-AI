namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Options de l'API d'offres d'emploi Jooble, lues dans la section <c>Offres:Jooble</c> de la configuration.
/// </summary>
/// <remarks>
/// <para>
/// Jooble délivre une clé gratuite par pays, depuis le site du pays (par exemple https://ma.jooble.org/api/about
/// pour le Maroc, https://ae.jooble.org/api/about pour les Émirats). Les clés vont dans <see cref="Cles"/>, indexées
/// par code de pays : <c>dotnet user-secrets set "Offres:Jooble:Cles:ma" "…" --project src/JobTracker.Api</c>.
/// <see cref="Cle"/> sert de clé commune aux pays de <see cref="PaysCle"/> qui n'ont pas la leur.
/// </para>
/// <para>
/// Comme pour Adzuna, les clés ne doivent jamais figurer dans <c>appsettings.json</c> : secrets utilisateur en
/// développement, variables d'environnement ailleurs (<c>Offres__Jooble__Cles__ma</c>).
/// </para>
/// </remarks>
public sealed class OptionsJooble
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Offres:Jooble";

    /// <summary>Clés par pays (code ISO en minuscules → clé).</summary>
    public Dictionary<string, string> Cles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Clé commune, utilisée pour les pays de <see cref="PaysCle"/> sans clé dédiée.</summary>
    public string? Cle { get; set; }

    /// <summary>Pays couverts par <see cref="Cle"/> (vide : Maroc et pays du Golfe).</summary>
    public List<string> PaysCle { get; set; } = [];

    /// <summary>URL de base de l'API (doit se terminer par une barre oblique) ; la clé y est ajoutée.</summary>
    public string UrlBase { get; set; } = "https://jooble.org/api/";

    /// <summary>Pays couverts par la clé commune quand <see cref="PaysCle"/> est vide.</summary>
    public static readonly IReadOnlyList<string> PaysCleParDefaut = ["ma", "ae", "sa", "qa", "kw", "bh", "om"];

    /// <summary>Clé à utiliser pour ce pays, ou <c>null</c> si aucune n'est configurée.</summary>
    public string? CleDuPays(string pays)
    {
        var code = pays.Trim().ToLowerInvariant();
        if (Cles.TryGetValue(code, out var dediee) && !string.IsNullOrWhiteSpace(dediee))
        {
            return dediee.Trim();
        }

        var couverts = PaysCle.Count > 0 ? PaysCle : PaysCleParDefaut;
        return !string.IsNullOrWhiteSpace(Cle) && couverts.Any(p => string.Equals(p.Trim(), code, StringComparison.OrdinalIgnoreCase))
            ? Cle.Trim()
            : null;
    }

    /// <summary>Indique si au moins une clé est renseignée.</summary>
    public bool EstConfiguree() =>
        !string.IsNullOrWhiteSpace(Cle) || Cles.Values.Any(c => !string.IsNullOrWhiteSpace(c));
}
