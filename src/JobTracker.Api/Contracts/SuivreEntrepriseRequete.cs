namespace JobTracker.Api.Contracts;

/// <summary>Corps de l'ajout d'une entreprise suivie.</summary>
/// <param name="Nom">Nom de l'entreprise (ex. « Desjardins »).</param>
public sealed record SuivreEntrepriseRequete(string Nom);
