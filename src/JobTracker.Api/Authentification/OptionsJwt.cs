namespace JobTracker.Api.Authentification;

/// <summary>
/// Options des jetons JWT, lues dans la section <c>Jwt</c> de la configuration.
/// </summary>
/// <remarks>
/// La clé de signature est un secret : elle ne doit jamais figurer dans <c>appsettings.json</c>.
/// En développement, la stocker avec <c>dotnet user-secrets set "Jwt:Cle" "..."</c> ;
/// en production, dans une variable d'environnement (<c>Jwt__Cle</c>) ou un coffre de secrets.
/// </remarks>
public sealed class OptionsJwt
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Jwt";

    /// <summary>Longueur minimale de la clé (32 caractères, soit au moins 256 bits pour HMAC-SHA256).</summary>
    public const int LongueurMinimaleCle = 32;

    /// <summary>Émetteur (<c>iss</c>) des jetons.</summary>
    public string Emetteur { get; set; } = "JobTracker-AI";

    /// <summary>Audience (<c>aud</c>) des jetons.</summary>
    public string Audience { get; set; } = "JobTracker-AI";

    /// <summary>Clé symétrique de signature (secret, au moins <see cref="LongueurMinimaleCle"/> caractères).</summary>
    public string? Cle { get; set; }

    /// <summary>Durée de validité d'un jeton, en minutes.</summary>
    public int DureeMinutes { get; set; } = 60;

    /// <summary>Vrai si la clé est présente et assez longue.</summary>
    public bool CleEstValide => !string.IsNullOrWhiteSpace(Cle) && Cle.Length >= LongueurMinimaleCle;
}
