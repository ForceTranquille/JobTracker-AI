namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps de la requête de connexion.
/// </summary>
/// <param name="NomUtilisateur">Nom d'utilisateur du compte unique.</param>
/// <param name="MotDePasse">Mot de passe en clair (transmis uniquement en HTTPS en production).</param>
public sealed record RequeteConnexion(string? NomUtilisateur, string? MotDePasse);
