using Microsoft.AspNetCore.Identity;

namespace JobTracker.Api.Authentification;

/// <summary>
/// Hachage et vérification du mot de passe du compte unique, avec
/// <see cref="PasswordHasher{TUser}"/> d'ASP.NET Core Identity (PBKDF2, sel aléatoire).
/// </summary>
public static class HachageMotDePasse
{
    /// <summary>
    /// Valeur passée comme « utilisateur » au hacheur. <see cref="PasswordHasher{TUser}"/> ne l'utilise pas,
    /// mais la même valeur est employée partout par cohérence.
    /// </summary>
    public const string Utilisateur = "compte";

    private static readonly PasswordHasher<string> Hacheur = new();

    /// <summary>
    /// Hachage d'un mot de passe aléatoire, utilisé quand aucun hachage valide n'est configuré :
    /// la vérification coûte alors le même temps et échoue toujours.
    /// </summary>
    private static readonly string HachageFactice = Hacheur.HashPassword(Utilisateur, Guid.NewGuid().ToString("N"));

    /// <summary>Retourne le hachage du mot de passe donné.</summary>
    public static string Hacher(string motDePasse) => Hacheur.HashPassword(Utilisateur, motDePasse);

    /// <summary>
    /// Vérifie le mot de passe contre le hachage. Un hachage absent ou mal formé est remplacé par un
    /// hachage factice : la vérification est toujours effectuée (temps de réponse comparable) et échoue.
    /// </summary>
    /// <param name="hachage">Hachage configuré (peut être <c>null</c> ou invalide).</param>
    /// <param name="motDePasse">Mot de passe saisi.</param>
    public static bool Verifier(string? hachage, string motDePasse)
    {
        var hachageConfigure = !string.IsNullOrWhiteSpace(hachage);
        try
        {
            var resultat = Hacheur.VerifyHashedPassword(
                Utilisateur,
                hachageConfigure ? hachage! : HachageFactice,
                motDePasse);

            return hachageConfigure && resultat != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // Hachage configuré mal formé (base64 invalide) : on vérifie quand même contre le factice.
            Hacheur.VerifyHashedPassword(Utilisateur, HachageFactice, motDePasse);
            return false;
        }
    }
}
