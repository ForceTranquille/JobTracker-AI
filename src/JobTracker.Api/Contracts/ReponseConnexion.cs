namespace JobTracker.Api.Contracts;

/// <summary>
/// Réponse d'une connexion réussie.
/// </summary>
/// <param name="Jeton">Jeton JWT à envoyer dans l'en-tête <c>Authorization: Bearer &lt;jeton&gt;</c>.</param>
/// <param name="ExpireLeUtc">Date et heure d'expiration du jeton (UTC).</param>
public sealed record ReponseConnexion(string Jeton, DateTime ExpireLeUtc);
