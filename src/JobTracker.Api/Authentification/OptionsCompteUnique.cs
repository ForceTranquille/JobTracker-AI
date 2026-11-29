namespace JobTracker.Api.Authentification;

/// <summary>
/// Compte unique de l'application (portfolio mono-utilisateur), lu dans la section <c>Compte</c>.
/// </summary>
/// <remarks>
/// Le mot de passe n'est jamais stocké en clair : seul son hachage (format
/// <see cref="Microsoft.AspNetCore.Identity.PasswordHasher{TUser}"/>, PBKDF2) est conservé, dans les
/// secrets utilisateur. Le hachage s'obtient avec
/// <c>dotnet run --project src/JobTracker.Api -- hacher-mot-de-passe &lt;motdepasse&gt;</c>.
/// </remarks>
public sealed class OptionsCompteUnique
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Compte";

    /// <summary>Nom d'utilisateur attendu à la connexion ; vide si aucun compte n'est configuré.</summary>
    public string NomUtilisateur { get; set; } = string.Empty;

    /// <summary>Hachage du mot de passe (secret).</summary>
    public string? MotDePasseHache { get; set; }
}
