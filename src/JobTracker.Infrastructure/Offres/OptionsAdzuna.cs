namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Options de l'API d'offres d'emploi Adzuna, lues dans la section <c>Offres:Adzuna</c> de la configuration.
/// </summary>
/// <remarks>
/// Les clés (gratuites, sur https://developer.adzuna.com) ne doivent jamais figurer dans <c>appsettings.json</c> :
/// en développement, les stocker avec <c>dotnet user-secrets</c> ; en production ou avec docker compose, dans des
/// variables d'environnement (<c>Offres__Adzuna__AppId</c>, <c>Offres__Adzuna__AppKey</c>). Sans clés, les offres
/// d'exemple (<see cref="FournisseurOffresExemple"/>) sont utilisées.
/// </remarks>
public sealed class OptionsAdzuna
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Offres:Adzuna";

    /// <summary>Identifiant d'application Adzuna (<c>app_id</c>).</summary>
    public string? AppId { get; set; }

    /// <summary>Clé d'application Adzuna (<c>app_key</c>, secret).</summary>
    public string? AppKey { get; set; }

    /// <summary>Code du pays interrogé (« ca » pour le Canada).</summary>
    public string Pays { get; set; } = "ca";

    /// <summary>URL de base de l'API (doit se terminer par une barre oblique).</summary>
    public string UrlBase { get; set; } = "https://api.adzuna.com/v1/api/";

    /// <summary>Indique si les deux clés sont renseignées.</summary>
    public bool EstConfiguree() => !string.IsNullOrWhiteSpace(AppId) && !string.IsNullOrWhiteSpace(AppKey);
}
