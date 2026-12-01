namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Options de l'API d'offres d'emploi Jooble, lues dans la section <c>Offres:Jooble</c> de la configuration.
/// </summary>
/// <remarks>
/// <para>
/// Jooble délivre une clé gratuite par pays, depuis le site du pays (par exemple https://ma.jooble.org/api/about
/// pour le Maroc, https://uk.jooble.org/api/about pour le Royaume-Uni). Chaque clé ne fonctionne que sur l'API de
/// son site : une clé du Maroc envoyée à jooble.org est refusée (403), une clé de jooble.org ne donne que des
/// offres américaines. Les clés vont dans <see cref="Cles"/>, indexées par code de pays :
/// <c>dotnet user-secrets set "Offres:Jooble:Cles:ma" "…" --project src/JobTracker.Api</c>.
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

    /// <summary>API de jooble.org (États-Unis) ; les autres pays ont la leur, sur leur propre site.</summary>
    public const string UrlBaseParDefaut = "https://jooble.org/api/";

    /// <summary>
    /// Site Jooble de chaque pays pris en charge (vérifié sur la liste des sites de Jooble) : le Royaume-Uni est
    /// « uk », et il n'y a pas de site pour le Luxembourg ni pour Oman.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> SitesParPays =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["us"] = "jooble.org",
            ["gb"] = "uk.jooble.org",
            ["ca"] = "ca.jooble.org",
            ["fr"] = "fr.jooble.org",
            ["be"] = "be.jooble.org",
            ["ch"] = "ch.jooble.org",
            ["de"] = "de.jooble.org",
            ["nl"] = "nl.jooble.org",
            ["es"] = "es.jooble.org",
            ["it"] = "it.jooble.org",
            ["ma"] = "ma.jooble.org",
            ["ae"] = "ae.jooble.org",
            ["sa"] = "sa.jooble.org",
            ["qa"] = "qa.jooble.org",
            ["kw"] = "kw.jooble.org",
            ["bh"] = "bh.jooble.org",
        };

    /// <summary>Clés par pays (code ISO en minuscules → clé), chacune demandée sur le site Jooble du pays.</summary>
    public Dictionary<string, string> Cles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Clé sans pays dans son nom. Une clé ne valant que pour un site, elle n'est utilisée que pour les pays listés
    /// dans <see cref="PaysCle"/> (normalement un seul) ; sans <see cref="PaysCle"/>, elle est ignorée.
    /// </summary>
    public string? Cle { get; set; }

    /// <summary>Pays de la clé <see cref="Cle"/> (vide : la clé n'est pas utilisée).</summary>
    public List<string> PaysCle { get; set; } = [];

    /// <summary>
    /// URL de base de l'API (se termine par une barre oblique ; la clé y est ajoutée). Laissée par défaut, chaque pays
    /// utilise l'API de son site (<see cref="UrlDuPays"/>) ; modifiée (serveur de test, proxy), elle sert pour tous.
    /// </summary>
    public string UrlBase { get; set; } = UrlBaseParDefaut;

    /// <summary>
    /// API à appeler pour ce pays (<c>https://ma.jooble.org/api/</c>…), l'<see cref="UrlBase"/> configurée si elle
    /// diffère de celle par défaut, ou <c>null</c> si Jooble n'a pas de site pour ce pays.
    /// </summary>
    public Uri? UrlDuPays(string pays)
    {
        var configuree = Normaliser(UrlBase);
        if (configuree is not null && !string.Equals(configuree, UrlBaseParDefaut, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(configuree, "http://jooble.org/api/", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(configuree, UriKind.Absolute);
        }

        return SitesParPays.TryGetValue((pays ?? string.Empty).Trim(), out var site)
            ? new Uri($"https://{site}/api/", UriKind.Absolute)
            : null;
    }

    /// <summary>Clé à utiliser pour ce pays, ou <c>null</c> si aucune n'est configurée.</summary>
    public string? CleDuPays(string pays)
    {
        var code = pays.Trim().ToLowerInvariant();
        if (Cles.TryGetValue(code, out var dediee) && !string.IsNullOrWhiteSpace(dediee))
        {
            return dediee.Trim();
        }

        return !string.IsNullOrWhiteSpace(Cle) && PaysCle.Any(p => string.Equals(p.Trim(), code, StringComparison.OrdinalIgnoreCase))
            ? Cle.Trim()
            : null;
    }

    /// <summary>Indique si au moins une clé est renseignée.</summary>
    public bool EstConfiguree() =>
        !string.IsNullOrWhiteSpace(Cle) || Cles.Values.Any(c => !string.IsNullOrWhiteSpace(c));

    /// <summary>URL sans espaces, terminée par une barre oblique (sinon la clé remplacerait le dernier segment).</summary>
    private static string? Normaliser(string? url) =>
        string.IsNullOrWhiteSpace(url) ? null : url.Trim().TrimEnd('/') + "/";
}
