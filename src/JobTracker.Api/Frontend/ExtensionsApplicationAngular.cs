using System.Globalization;

namespace JobTracker.Api.Frontend;

/// <summary>
/// Service de l'application Angular compilée (dossier <c>wwwroot</c>) par l'API : un seul déploiement
/// pour le frontend et le backend, sur la même origine (aucun CORS nécessaire).
/// </summary>
/// <remarks>
/// Le service n'est activé que si <c>wwwroot/index.html</c> existe, c'est-à-dire dans l'image Docker ou le
/// paquet publié. En développement (<c>ng serve</c> et son proxy) et dans les tests d'intégration
/// habituels, le dossier est absent : l'API se comporte exactement comme avant.
/// </remarks>
public static class ExtensionsApplicationAngular
{
    /// <summary>Nom de la contrainte de route qui exclut le préfixe <c>api</c>.</summary>
    public const string NomContrainteHorsApi = "horsapi";

    /// <summary>Page d'entrée de l'application Angular.</summary>
    private const string PageEntree = "index.html";

    /// <summary>Enregistre la contrainte de route <see cref="ContrainteHorsApi"/> (« horsapi »).</summary>
    public static IServiceCollection AddApplicationAngular(this IServiceCollection services)
    {
        services.Configure<RouteOptions>(options =>
            options.ConstraintMap[NomContrainteHorsApi] = typeof(ContrainteHorsApi));
        return services;
    }

    /// <summary>
    /// Si <c>wwwroot/index.html</c> existe, sert les fichiers statiques et renvoie <c>index.html</c> pour les
    /// routes du client Angular (rafraîchissement de <c>/candidatures/…</c>, lien direct, etc.).
    /// </summary>
    /// <remarks>
    /// Le repli (<c>MapFallbackToFile</c>) ne s'applique qu'aux chemins sans extension de fichier
    /// (<c>nonfile</c>) qui ne commencent pas par <c>api</c> (<c>horsapi</c>). Une route d'API inconnue répond
    /// donc 404 (et non la page HTML), et une méthode HTTP non prise en charge sur une route d'API existante
    /// répond toujours 405 : un repli qui accepterait aussi <c>/api/…</c> serait choisi à la place du 405.
    /// Les points de terminaison explicites (<c>/health</c>, <c>/openapi</c>, <c>/scalar</c>) restent
    /// prioritaires, car un repli n'est retenu que si aucune autre route ne correspond.
    /// </remarks>
    /// <returns><c>true</c> si l'application Angular est servie.</returns>
    public static bool UtiliserApplicationAngular(this WebApplication app)
    {
        var racineWeb = app.Environment.WebRootPath;
        if (string.IsNullOrEmpty(racineWeb) || !File.Exists(Path.Combine(racineWeb, PageEntree)))
        {
            return false;
        }

        // Fichiers compilés (noms avec empreinte, ex. main-HC5XEMK6.js) : cache HTTP par ETag/Last-Modified.
        app.UseDefaultFiles();
        app.UseStaticFiles();

        // index.html ne doit pas rester en cache : il référence les fichiers de la version déployée.
        var optionsPageEntree = new StaticFileOptions
        {
            OnPrepareResponse = contexte => contexte.Context.Response.Headers.CacheControl = "no-cache",
        };

        // Anonyme : la page d'accueil doit s'afficher avant la connexion (la politique par défaut exige un jeton).
        app.MapFallbackToFile($"{{*chemin:nonfile:{NomContrainteHorsApi}}}", PageEntree, optionsPageEntree)
            .AllowAnonymous();

        return true;
    }
}

/// <summary>
/// Contrainte de route : refuse les chemins dont le premier segment est <c>api</c> (insensible à la casse).
/// </summary>
/// <remarks>Appliquée au paramètre « fourre-tout » du repli Angular (valeur sans la barre oblique initiale).</remarks>
public sealed class ContrainteHorsApi : IRouteConstraint
{
    /// <inheritdoc />
    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (!values.TryGetValue(routeKey, out var valeur) || valeur is null)
        {
            // Chemin racine « / » : c'est bien une route du client.
            return true;
        }

        var chemin = Convert.ToString(valeur, CultureInfo.InvariantCulture) ?? string.Empty;
        return !EstCheminApi(chemin);
    }

    /// <summary>Vrai si le chemin (sans barre oblique initiale) vaut <c>api</c> ou commence par <c>api/</c>.</summary>
    public static bool EstCheminApi(string chemin)
    {
        ArgumentNullException.ThrowIfNull(chemin);

        var normalise = chemin.TrimStart('/');
        return normalise.Equals("api", StringComparison.OrdinalIgnoreCase)
            || normalise.StartsWith("api/", StringComparison.OrdinalIgnoreCase);
    }
}
